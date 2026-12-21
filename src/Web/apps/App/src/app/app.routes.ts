import { Routes } from '@angular/router';
import { developmentRoutes } from './development.routes';
import { Welcome } from './pages/welcome/welcome';

export const routes: Routes = [{ path: '', pathMatch: 'full', component: Welcome }, ...developmentRoutes];
