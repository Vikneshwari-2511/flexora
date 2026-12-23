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
  ready = signal(false);
  get<T>(path: string) {
    return firstValueFrom(this.http.get<T>('/api/v1/' + path));
  }
  async post<T = void>(path: string, body: unknown = {}) {
    const { token } = await this.get<{ token: string }>('auth/csrf');
    return firstValueFrom(
      this.http.post<T>('/api/v1/' + path, body, { headers: { 'X-XSRF-TOKEN': token } }),
    );
  }
  private pending?: Promise<boolean>;
  session() {
    return (this.pending ??= this.get<{ email: string }>('auth/me')
      .then((r) => {
        this.email.set(r.email);
        return true;
      })
      .catch(() => {
        this.email.set('');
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
  if (e.status === 401) return 'Check your email and password, then try again.';
  if (e.status === 403) return 'Your account does not have access to this action.';
  if (e.status === 409) return e.error?.error ?? 'Already registered. Try signing in.';
  if (e.status === 400) return e.error?.error ?? 'Check the highlighted fields and try again.';
  return 'Cannot reach Flexora. Check that the API is running and try again.';
}
