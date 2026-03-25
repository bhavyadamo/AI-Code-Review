import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { NavbarComponent } from './shared/navbar/navbar.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, NavbarComponent],
  template: `
    <div class="min-h-screen bg-gray-50 flex flex-col">
      <app-navbar></app-navbar>
      <main class="flex-1 container mx-auto px-4 py-6 max-w-7xl">
        <router-outlet></router-outlet>
      </main>
      <footer class="bg-white border-t border-gray-100 py-3 text-center text-xs text-gray-400">
        AI Code Review &amp; Risk Intelligence Platform &copy; {{ currentYear }} &mdash; Powered by Gemini AI &amp; Azure DevOps
      </footer>
    </div>
  `
})
export class AppComponent {
  currentYear = new Date().getFullYear();
}
