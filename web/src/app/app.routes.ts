import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./pages/home').then((m) => m.HomePage), title: 'LomStack Menu · Your PDF menu as a fast menu page' },
  { path: 'edit/:id', loadComponent: () => import('./editor/editor').then((m) => m.EditorPage), title: 'Your menu · LomStack Menu' },
  { path: 'sample', loadComponent: () => import('./editor/editor').then((m) => m.EditorPage), data: { sample: true }, title: 'Sample review · LomStack Menu' },
  { path: 'report/:slug', loadComponent: () => import('./pages/report').then((m) => m.ReportPage), title: 'Report a menu · LomStack Menu' },
  { path: 'how-it-works', loadComponent: () => import('./pages/how').then((m) => m.HowPage), title: 'How it works · LomStack Menu' },
  { path: 'privacy', loadComponent: () => import('./pages/legal').then((m) => m.PrivacyPage), title: 'Privacy · LomStack Menu' },
  { path: 'terms', loadComponent: () => import('./pages/legal').then((m) => m.TermsPage), title: 'Terms · LomStack Menu' },
  { path: '**', redirectTo: '' },
];
