import { inject } from '@angular/core';
import { Routes, Router, CanActivateFn } from '@angular/router';
import { Api } from './api';
import { Home } from './home';
const signedIn: CanActivateFn = async () => {
  const router = inject(Router);
  return (await inject(Api).session()) || router.parseUrl('/login');
};
export const routes: Routes = [
  { path: '', component: Home },
  { path: 'login', loadComponent: () => import('./account').then((m) => m.Account) },
  { path: 'register', loadComponent: () => import('./account').then((m) => m.Account) },
  {
    path: 'dashboard',
    canActivate: [signedIn],
    loadComponent: () => import('./studio').then((m) => m.Studio),
  },
  { path: 'platform', canActivate: [signedIn], loadComponent: () => import('./platform').then((m) => m.Platform) },
  { path: 'site/:slug', loadComponent: () => import('./storefront').then((m) => m.PublicSite) },
  { path: '**', redirectTo: '' },
];
