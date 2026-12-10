import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth.guards';
import { Login } from './pages/login/login';
import { NoAccess } from './pages/no-access/no-access';
import { Preview } from './pages/preview/preview';
import { RunHistory } from './pages/runs/run-history';
import { RunReview } from './pages/runs/run-review';

export const routes: Routes = [
  { path: 'login', component: Login, title: 'Sign in' },
  {
    path: '',
    canActivate: [authGuard],
    children: [
      { path: 'no-access', component: NoAccess, title: 'No access' },
      {
        path: '',
        canActivate: [adminGuard],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'runs' },
          { path: 'runs', component: RunHistory, title: 'Run history' },
          { path: 'runs/:runCode', component: RunReview, title: 'Run review' },
          { path: 'preview', component: Preview, title: 'Replenishment preview' },
        ],
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
