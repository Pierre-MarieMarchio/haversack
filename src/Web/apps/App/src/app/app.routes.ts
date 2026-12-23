import { Routes } from '@angular/router';
import { signedInGuard, signedInMatch } from './core/session/guards/signed-in.guard';
import { developmentRoutes } from './development.routes';
import { DocumentView } from './pages/document/document';
import { FolderView } from './pages/folder/folder';
import { Home } from './pages/home/home';
import { NewSpace } from './pages/new-space/new-space';
import { Profile } from './pages/profile/profile';
import { SignIn } from './pages/sign-in/sign-in';
import { SpaceView } from './pages/space/space';
import { Welcome } from './pages/welcome/welcome';

export const routes: Routes = [
  { path: '', pathMatch: 'full', canMatch: [signedInMatch], component: Home },
  { path: '', pathMatch: 'full', component: Welcome },
  { path: 'profile', canActivate: [signedInGuard], component: Profile },
  { path: 'sign-in', component: SignIn },
  { path: 'spaces/new', canActivate: [signedInGuard], component: NewSpace },
  {
    path: 'spaces/:spaceId',
    canActivate: [signedInGuard],
    component: SpaceView,
    children: [{ path: 'folders/:folderId', component: FolderView }],
  },
  {
    path: 'spaces/:spaceId/documents/:documentId',
    canActivate: [signedInGuard],
    canDeactivate: [(view: DocumentView) => view.mayLeave()],
    component: DocumentView,
  },
  ...developmentRoutes,
];
