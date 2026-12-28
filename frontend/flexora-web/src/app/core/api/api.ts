import { Injectable, signal, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export interface Business {
  id: string;
  name: string;
  slug: string;
  role: string;
}
export interface Plan {
  status: string;
  totalAmount?: number;
  lastChangedAt?: string;
  enabled: string[];
  items?: { code: string; unitPrice: number }[];
}
export interface Feature {
  code: string;
  name: string;
  monthlyPrice: number | null;
  isBaseFeature: boolean;
  requires: string[];
}
@Injectable({ providedIn: 'root' })
export class Api {
  private http = inject(HttpClient);
  email = signal('');
  platformAdmin = signal(false);
  ready = signal(false);
  download(path: string) {
    return firstValueFrom(this.http.get('/api/v1/' + path, { responseType: 'blob' }));
  }
  get<T>(path: string) {
    return firstValueFrom(this.http.get<T>('/api/v1/' + path));
  }
  async post<T = void>(path: string, body: unknown = {}) {
    return this.write<T>('POST', path, body);
  }
  async write<T = void>(method: string, path: string, body: unknown = null) {
    const { token } = await this.get<{ token: string }>('auth/csrf');
    return firstValueFrom(
      this.http.request<T>(method, '/api/v1/' + path, { body, headers: { 'X-XSRF-TOKEN': token } }),
    );
  }
  private pending?: Promise<boolean>;
  session() {
    return (this.pending ??= this.get<{ email: string; platformAdmin?: boolean }>('auth/me')
      .then((r) => {
        this.platformAdmin.set(r.platformAdmin === true);
        this.email.set(r.email);
        return true;
      })
      .catch(() => {
        this.platformAdmin.set(false);this.email.set('');
        return false;
      })
      .finally(() => {
        this.ready.set(true);
        this.pending = undefined;
      }));
  }
}
export function problem(e: unknown) {
  if (!(e instanceof HttpErrorResponse)) return 'Something went wrong. Please try again.';
  if (e.status === 429) return 'Too many attempts. Please wait a minute and try again.';
  if (e.status === 404) return 'This record is no longer available.';
  if (e.status === 413) return 'File too large. Choose an image up to 5 MiB.';
  if (e.status === 400 && typeof e.error === 'string') return e.error;
  if (e.status === 401) return 'Check your email and password, then try again.';
  if (e.status === 403) return 'Your account does not have access to this action.';
  if (e.status === 409) return e.error?.error ?? 'Already registered. Try signing in.';
  if (e.status === 400) return e.error?.error ?? 'Check the highlighted fields and try again.';
  return 'Cannot reach Flexora. Check that the API is running and try again.';
}
