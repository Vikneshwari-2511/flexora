import { inject } from '@angular/core';
import { Router, CanActivateFn } from '@angular/router';
import { Api } from '../api/api';
export const signedIn: CanActivateFn = async () => {
  const router = inject(Router);
  return (await inject(Api).session()) || router.parseUrl('/login');
};
export const adminOnly: CanActivateFn = async () => {
  const api = inject(Api),
    router = inject(Router);
  return ((await api.session()) && api.platformAdmin()) || router.parseUrl('/admin/login');
};
