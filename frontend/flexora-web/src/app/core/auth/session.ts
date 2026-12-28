import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class Session {
  private http = inject(HttpClient);
  email = signal('');
  platformAdmin = signal(false);
  ready = signal(false);
  private pending?: Promise<boolean>;
  session() {
    return (this.pending ??= firstValueFrom(
      this.http.get<{ email: string; platformAdmin?: boolean }>('/api/v1/auth/me'),
    )
      .then((r) => {
        this.platformAdmin.set(r.platformAdmin === true);
        this.email.set(r.email);
        return true;
      })
      .catch(() => {
        this.platformAdmin.set(false);
        this.email.set('');
        return false;
      })
      .finally(() => {
        this.ready.set(true);
        this.pending = undefined;
      }));
  }
}
