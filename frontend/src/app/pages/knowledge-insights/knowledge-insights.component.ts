import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatChipsModule } from '@angular/material/chips';
import { MatTabsModule } from '@angular/material/tabs';
import { InsightCountPipe } from '../../shared/pipes/insight-count.pipe';
import { TitleCasePipe } from '@angular/common';

interface KnowledgeItem {
  category: string;
  title: string;
  description: string;
  examples: string[];
  prevention: string;
  severity: 'Critical' | 'High' | 'Medium' | 'Low';
  icon: string;
  frequency: number;
}

@Component({
  selector: 'app-knowledge-insights',
  standalone: true,
  imports: [
    CommonModule, RouterLink, MatIconModule, MatButtonModule,
    MatExpansionModule, MatChipsModule, MatTabsModule,
    InsightCountPipe, TitleCasePipe
  ],
  templateUrl: './knowledge-insights.component.html'
})
export class KnowledgeInsightsComponent {
  activeCategory = 'all';

  categories = ['all', 'security', 'performance', 'quality', 'architecture'];

  insights: KnowledgeItem[] = [
    {
      category: 'security',
      title: 'Null Reference Risk',
      description: 'Accessing properties on null or undefined objects without proper null checks causes runtime crashes and security vulnerabilities.',
      examples: [
        'Accessing nested properties without null guards',
        'Not validating API responses before use',
        'Missing null checks on user input fields'
      ],
      prevention: 'Always validate inputs, use null-conditional operators (?.) and null-coalescing operators (??), implement defensive programming patterns.',
      severity: 'Critical',
      icon: 'null',
      frequency: 34
    },
    {
      category: 'security',
      title: 'Hardcoded Configuration & Secrets',
      description: 'Embedding API keys, passwords, or connection strings directly in source code exposes sensitive information.',
      examples: [
        'API keys hardcoded in frontend JavaScript',
        'Database passwords in configuration files',
        'Secret tokens committed to version control'
      ],
      prevention: 'Use environment variables, Azure Key Vault, or secure secret managers. Never commit secrets to repositories.',
      severity: 'Critical',
      icon: 'key',
      frequency: 28
    },
    {
      category: 'security',
      title: 'Missing Input Validation',
      description: 'Failing to validate and sanitize user input enables injection attacks, data corruption, and security breaches.',
      examples: [
        'SQL queries built with unescaped user input',
        'No length/type validation on form fields',
        'Missing server-side validation (trusting client)'
      ],
      prevention: 'Validate all inputs at every layer. Use parameterized queries, input sanitization libraries, and whitelist validation approaches.',
      severity: 'Critical',
      icon: 'security',
      frequency: 25
    },
    {
      category: 'performance',
      title: 'N+1 Query Problem',
      description: 'Executing one database query per record in a loop instead of fetching all needed data in a single query causes severe performance degradation.',
      examples: [
        'Loading related entities inside foreach loops',
        'Not using .Include() in Entity Framework',
        'Calling APIs repeatedly inside iterations'
      ],
      prevention: 'Use eager loading, batch queries, or JOINs to fetch all required data in a single database round trip.',
      severity: 'High',
      icon: 'storage',
      frequency: 21
    },
    {
      category: 'performance',
      title: 'Synchronous Blocking Calls',
      description: 'Using .Result, .Wait(), or Thread.Sleep() on async operations blocks threads and causes deadlocks in web applications.',
      examples: [
        'Calling .Result on Task in async context',
        'Thread.Sleep() instead of Task.Delay()',
        'Mixing async/await with synchronous methods'
      ],
      prevention: 'Always use async/await consistently throughout the call chain. Never block on async code in ASP.NET applications.',
      severity: 'High',
      icon: 'timer_off',
      frequency: 19
    },
    {
      category: 'performance',
      title: 'Missing Caching Strategy',
      description: 'Repeatedly fetching unchanged data from databases or external APIs without caching causes unnecessary load and slow response times.',
      examples: [
        'Re-fetching static configuration on every request',
        'No in-memory caching for frequently accessed data',
        'Missing HTTP cache headers for API responses'
      ],
      prevention: 'Implement appropriate caching at multiple layers: in-memory (MemoryCache), distributed (Redis), and HTTP response caching.',
      severity: 'Medium',
      icon: 'cached',
      frequency: 17
    },
    {
      category: 'quality',
      title: 'Insufficient Error Handling',
      description: 'Catching all exceptions silently or not handling specific error cases leads to silent failures and poor user experience.',
      examples: [
        'Empty catch blocks that swallow exceptions',
        'No logging in error handlers',
        'Generic error messages hiding root causes'
      ],
      prevention: 'Catch specific exceptions, log all errors with context, provide meaningful error messages, and implement proper error propagation.',
      severity: 'High',
      icon: 'error_outline',
      frequency: 23
    },
    {
      category: 'quality',
      title: 'Code Duplication (DRY Violations)',
      description: 'Copying and pasting similar code blocks instead of abstracting into reusable functions makes maintenance difficult and error-prone.',
      examples: [
        'Same validation logic repeated across multiple files',
        'Identical API call patterns not abstracted into services',
        'Copy-pasted business logic with minor variations'
      ],
      prevention: 'Extract common logic into shared utilities, services, and base classes. Follow the DRY (Dont Repeat Yourself) principle.',
      severity: 'Medium',
      icon: 'content_copy',
      frequency: 15
    },
    {
      category: 'quality',
      title: 'Magic Numbers & Strings',
      description: 'Using literal values directly in code without named constants makes code hard to understand and maintain.',
      examples: [
        'Using "200", "404" instead of HttpStatusCode enums',
        'Hardcoded timeout values scattered through code',
        'String literals used for comparison instead of constants'
      ],
      prevention: 'Define all constants with meaningful names using const, readonly, or enum. Group related constants in dedicated classes.',
      severity: 'Low',
      icon: 'format_quote',
      frequency: 12
    },
    {
      category: 'architecture',
      title: 'Tight Coupling & Missing Interfaces',
      description: 'Direct dependencies between classes instead of interface abstractions makes testing difficult and violates SOLID principles.',
      examples: [
        'New-ing up services directly in constructors',
        'No dependency injection usage',
        'Business logic in controllers instead of services'
      ],
      prevention: 'Use dependency injection everywhere, depend on interfaces not implementations, and follow SOLID principles.',
      severity: 'High',
      icon: 'account_tree',
      frequency: 14
    },
    {
      category: 'architecture',
      title: 'Missing Logging & Observability',
      description: 'Insufficient logging makes diagnosing production issues extremely difficult and increases mean time to resolution.',
      examples: [
        'No structured logging for important business events',
        'Missing correlation IDs for request tracing',
        'No metrics or health check endpoints'
      ],
      prevention: 'Implement structured logging (Serilog/NLog), add correlation IDs, create health endpoints, and set up monitoring dashboards.',
      severity: 'Medium',
      icon: 'monitor_heart',
      frequency: 11
    },
    {
      category: 'architecture',
      title: 'Inconsistent Async Patterns',
      description: 'Mixing synchronous and asynchronous code patterns creates deadlock risks and unpredictable behavior.',
      examples: [
        'Async methods not awaited properly',
        'Fire-and-forget without error handling',
        'ConfigureAwait not used in library code'
      ],
      prevention: 'Be consistent with async/await throughout the codebase. Use ConfigureAwait(false) in library code, always await tasks.',
      severity: 'High',
      icon: 'sync_problem',
      frequency: 9
    }
  ];

  get filteredInsights(): KnowledgeItem[] {
    if (this.activeCategory === 'all') return this.insights;
    return this.insights.filter(i => i.category === this.activeCategory);
  }

  get stats() {
    return {
      total: this.insights.length,
      critical: this.insights.filter(i => i.severity === 'Critical').length,
      high: this.insights.filter(i => i.severity === 'High').length,
      topIssue: this.insights.sort((a, b) => b.frequency - a.frequency)[0]?.title
    };
  }

  getSeverityClass(severity: string): string {
    switch (severity) {
      case 'Critical': return 'chip-critical';
      case 'High': return 'chip-high';
      case 'Medium': return 'chip-medium';
      default: return 'chip-low';
    }
  }

  getCategoryColor(category: string): string {
    const colors: Record<string, string> = {
      security: 'text-red-600 bg-red-50',
      performance: 'text-orange-600 bg-orange-50',
      quality: 'text-yellow-600 bg-yellow-50',
      architecture: 'text-purple-600 bg-purple-50'
    };
    return colors[category] || 'text-gray-600 bg-gray-50';
  }

  getCategoryIcon(category: string): string {
    const icons: Record<string, string> = {
      security: 'shield',
      performance: 'speed',
      quality: 'code_quality',
      architecture: 'architecture'
    };
    return icons[category] || 'category';
  }
}
