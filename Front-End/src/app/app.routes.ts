import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards/auth.guard';
import { AppShellComponent } from './shared/components/app-shell.component';

export const routes: Routes = [
  {
    path: 'auth',
    children: [
      {
        path: 'login',
        canActivate: [guestGuard],
        loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent)
      },
      {
        path: 'register',
        canActivate: [guestGuard],
        loadComponent: () => import('./features/auth/register.component').then((m) => m.RegisterComponent)
      },
      {
        path: 'forgot-password',
        loadComponent: () =>
          import('./features/auth/forgot-password.component').then((m) => m.ForgotPasswordComponent)
      },
      {
        path: 'reset-password',
        loadComponent: () =>
          import('./features/auth/reset-password.component').then((m) => m.ResetPasswordComponent)
      },
      {
        path: 'confirm-email',
        loadComponent: () =>
          import('./features/auth/confirm-email.component').then((m) => m.ConfirmEmailComponent)
      },
      {
        path: 'confirm-email-change',
        loadComponent: () =>
          import('./features/auth/confirm-email.component').then((m) => m.ConfirmEmailComponent)
      },
      { path: '', redirectTo: 'login', pathMatch: 'full' }
    ]
  },
  {
    path: '',
    component: AppShellComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent)
      },
      {
        path: 'ai',
        loadComponent: () =>
          import('./features/ai/ai-operations.component').then((m) => m.AiOperationsComponent)
      },
      {
        path: 'shipments',
        loadComponent: () =>
          import('./features/shipments/shipments-list.component').then((m) => m.ShipmentsListComponent)
      },
      {
        path: 'shipments/:id',
        loadComponent: () =>
          import('./features/shipments/shipment-detail.component').then((m) => m.ShipmentDetailComponent)
      },
      {
        path: 'vehicles',
        loadComponent: () =>
          import('./features/vehicles/vehicles.component').then((m) => m.VehiclesComponent)
      },
      {
        path: 'vehicles/:id',
        loadComponent: () =>
          import('./features/vehicles/vehicle-detail.component').then((m) => m.VehicleDetailComponent)
      },
      {
        path: 'drivers',
        loadComponent: () =>
          import('./features/drivers/drivers-list.component').then((m) => m.DriversListComponent)
      },
      {
        path: 'drivers/:id',
        loadComponent: () =>
          import('./features/drivers/driver-detail.component').then((m) => m.DriverDetailComponent)
      },
      {
        path: 'shifts',
        loadComponent: () => import('./features/shifts/shifts.component').then((m) => m.ShiftsComponent)
      },
      {
        path: 'warehouses',
        loadComponent: () =>
          import('./features/warehouses/warehouses-list.component').then((m) => m.WarehousesListComponent)
      },
      {
        path: 'warehouses/:id',
        loadComponent: () =>
          import('./features/warehouses/warehouse-detail.component').then((m) => m.WarehouseDetailComponent)
      },
      {
        path: 'inventory',
        loadComponent: () =>
          import('./features/inventory/inventory.component').then((m) => m.InventoryComponent)
      },
      {
        path: 'invoices',
        loadComponent: () =>
          import('./features/invoices/invoices.component').then((m) => m.InvoicesComponent)
      },
      {
        path: 'invoices/:id',
        loadComponent: () =>
          import('./features/invoices/invoice-detail.component').then((m) => m.InvoiceDetailComponent)
      },
      {
        path: 'payments',
        loadComponent: () =>
          import('./features/payments/payments.component').then((m) => m.PaymentsComponent)
      },
      {
        path: 'claims',
        loadComponent: () =>
          import('./features/claims/claims-list.component').then((m) => m.ClaimsListComponent)
      },
      {
        path: 'claims/:id',
        loadComponent: () =>
          import('./features/claims/claim-detail.component').then((m) => m.ClaimDetailComponent)
      },
      {
        path: 'profile',
        loadComponent: () =>
          import('./features/profile/profile.component').then((m) => m.ProfileComponent)
      },
      {
        path: 'admin/users',
        canActivate: [roleGuard(['Admin', 'SuperAdmin'])],
        loadComponent: () =>
          import('./features/admin/admin-users.component').then((m) => m.AdminUsersComponent)
      },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
