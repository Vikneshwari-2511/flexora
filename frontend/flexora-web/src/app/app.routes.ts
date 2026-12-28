import { Routes } from '@angular/router';
import { signedIn, adminOnly } from './core/guards/session';
export const routes: Routes = [
  { path: '', loadComponent: () => import('./features/home/home').then(m => m.Home) },
  { path:'business/:slug',loadComponent:()=>import('./features/home/details').then(m=>m.Details) },
  { path:'demo/:code',loadComponent:()=>import('./features/home/directory').then(m=>m.Directory) },
  { path: 'login', loadComponent: () => import('./features/auth/account').then((m) => m.Account) },
  { path: 'register', loadComponent: () => import('./features/auth/account').then((m) => m.Account) },
  {
    path: 'dashboard',
    canActivate: [signedIn],
    loadComponent: () => import('./features/dashboard/studio').then((m) => m.Studio),
  },
  { path:'admin/login',loadComponent:()=>import('./features/auth/account').then(m=>m.Account) },
  { path:'admin/dashboard',redirectTo:'platform',pathMatch:'full'},
  { path: 'platform', canActivate: [adminOnly], loadComponent: () => import('./features/platform/platform').then((m) => m.Platform) },
  { path: 'site/:slug', loadComponent: () => import('./features/storefront/storefront').then((m) => m.PublicSite) },
  { path: '**', redirectTo: '' },
];
