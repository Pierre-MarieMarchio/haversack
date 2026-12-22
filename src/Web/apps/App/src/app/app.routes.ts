import { Routes } from '@angular/router';
import { signedInGuard, signedInMatch } from './core/session/guards/signed-in.guard';
import { developmentRoutes } from './development.routes';
import { Home } from './pages/home/home';
import { Profile } from './pages/profile/profile';
import { SignIn } from './pages/sign-in/sign-in';
import { Welcome } from './pages/welcome/welcome';

export const routes: Routes = [
  { path: '', pathMatch: 'full', canMatch: [signedInMatch], component: Home },
  { path: '', pathMatch: 'full', component: Welcome },
  { path: 'profile', canActivate: [signedInGuard], component: Profile },
  { path: 'sign-in', component: SignIn },
  ...developmentRoutes,
];
