import { Routes } from '@angular/router';
import { signedInMatch } from './core/session/signed-in.guard';
import { developmentRoutes } from './development.routes';
import { Home } from './pages/home/home';
import { SignIn } from './pages/sign-in/sign-in';
import { Welcome } from './pages/welcome/welcome';

export const routes: Routes = [
  { path: '', pathMatch: 'full', canMatch: [signedInMatch], component: Home },
  { path: '', pathMatch: 'full', component: Welcome },
  { path: 'sign-in', component: SignIn },
  ...developmentRoutes,
];
