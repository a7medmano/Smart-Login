import { Routes } from '@angular/router';
import { signedIn } from './auth/auth.guard';

export const routes: Routes = [
  {
    path: '',
    title: 'Login',
    loadComponent: () => import('./pages/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'signup',
    title: 'Login',
    loadComponent: () => import('./pages/signup.page').then((m) => m.SignupPage),
  },
  {
    path: 'home',
    title: 'Login',
    canActivate: [signedIn],
    loadComponent: () => import('./pages/home.page').then((m) => m.HomePage),
  },
  { path: '**', redirectTo: '' },
];
