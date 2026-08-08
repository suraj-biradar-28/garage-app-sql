import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent) },
  { path: 'register', loadComponent: () => import('./features/auth/register.component').then(m => m.RegisterComponent) },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./features/garage-list/garage-list.component').then(m => m.GarageListComponent)
  },
  {
    path: 'booking/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./features/booking-status/booking-status.component').then(m => m.BookingStatusComponent)
  },
  {
    path: 'owner',
    canActivate: [roleGuard('GarageOwner')],
    loadComponent: () => import('./features/garage-dashboard/garage-dashboard.component').then(m => m.GarageDashboardComponent)
  },
  {
    path: 'admin',
    canActivate: [roleGuard('Admin')],
    loadComponent: () => import('./features/admin/admin-dashboard.component').then(m => m.AdminDashboardComponent)
  },
  { path: '**', redirectTo: '' }
];
