import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { CommonModule } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, MatIconModule, MatButtonModule, MatTooltipModule],
  template: `
    <nav class="bg-white border-b border-gray-100 shadow-sm sticky top-0 z-50">
      <div class="container mx-auto px-4 max-w-7xl">
        <div class="flex items-center justify-between h-16">

          <!-- Brand -->
          <a routerLink="/dashboard" class="flex items-center gap-3 no-underline">
            <div class="w-9 h-9 bg-indigo-600 rounded-lg flex items-center justify-center">
              <mat-icon class="text-white text-lg">code</mat-icon>
            </div>
            <div>
              <span class="font-bold text-gray-900 text-base block leading-tight">AI Code Review</span>
              <span class="text-xs text-gray-400 block leading-tight">Risk Intelligence Platform</span>
            </div>
          </a>

          <!-- Nav Links -->
          <div class="flex items-center gap-1">
            <a routerLink="/dashboard"
               routerLinkActive="bg-indigo-50 text-indigo-700"
               [routerLinkActiveOptions]="{exact: true}"
               class="flex items-center gap-1.5 px-3 py-2 rounded-lg text-sm font-medium text-gray-600 hover:bg-gray-100 hover:text-gray-900 transition-colors">
              <mat-icon class="text-base" style="font-size:18px;width:18px;height:18px;">dashboard</mat-icon>
              Dashboard
            </a>

            <a routerLink="/knowledge-insights"
               routerLinkActive="bg-indigo-50 text-indigo-700"
               class="flex items-center gap-1.5 px-3 py-2 rounded-lg text-sm font-medium text-gray-600 hover:bg-gray-100 hover:text-gray-900 transition-colors">
              <mat-icon class="text-base" style="font-size:18px;width:18px;height:18px;">insights</mat-icon>
              Insights
            </a>
          </div>

          <!-- Status indicator -->
          <div class="flex items-center gap-2 text-xs text-gray-500">
            <div class="w-2 h-2 rounded-full bg-green-400 animate-pulse"></div>
            <span class="hidden sm:inline">Azure DevOps Connected</span>
          </div>
        </div>
      </div>
    </nav>
  `
})
export class NavbarComponent {}
