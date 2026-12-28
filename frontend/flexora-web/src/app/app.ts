import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Api, problem } from './core/api/api';
@Component({ selector: 'app-root', imports: [RouterLink, RouterOutlet], templateUrl: './app.html' })
export class App {
  api = inject(Api);
  router = inject(Router);
  error = signal('');
  constructor() {
    void this.api.session();
  }
  async logout() {
    try {
      await this.api.post('auth/logout');
      this.api.email.set('');this.api.platformAdmin.set(false);
      this.error.set('');
      await this.router.navigateByUrl('/');
    } catch (e) {
      this.error.set(problem(e));
    }
  }
}
