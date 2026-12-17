import { Routes } from '@angular/router';

export const developmentRoutes: Routes = [
  { path: 'ui', loadComponent: () => import('./ui-page/ui-page').then((page) => page.UiPage) },
];
