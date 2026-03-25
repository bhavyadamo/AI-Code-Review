import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'dashboard',
    pathMatch: 'full'
  },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./pages/pr-list/pr-list.component').then(m => m.PrListComponent),
    title: 'PR Dashboard - AI Code Review'
  },
  {
    path: 'pr/:id',
    loadComponent: () =>
      import('./pages/pr-detail/pr-detail.component').then(m => m.PrDetailComponent),
    title: 'PR Review - AI Code Review'
  },
  {
    path: 'knowledge-insights',
    loadComponent: () =>
      import('./pages/knowledge-insights/knowledge-insights.component').then(m => m.KnowledgeInsightsComponent),
    title: 'Knowledge Insights - AI Code Review'
  },
  {
    path: '**',
    redirectTo: 'dashboard'
  }
];
