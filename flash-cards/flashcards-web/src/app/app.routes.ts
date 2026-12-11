import { Routes } from '@angular/router';
import { TestComponent } from './test/test.component';
import { AdminComponent } from './admin/admin.component';

export const routes: Routes = [
  { path: '', redirectTo: 'study', pathMatch: 'full' },
  { path: 'study', component: TestComponent },
  { path: 'admin', component: AdminComponent },
  { path: '**', redirectTo: 'study' }
];
