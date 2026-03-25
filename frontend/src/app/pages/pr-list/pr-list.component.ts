import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatBadgeModule } from '@angular/material/badge';
import { ApiService } from '../../services/api.service';
import { PrDto } from '../../models';
import { PrsWithRiskPipe } from '../../shared/pipes/prs-with-risk.pipe';

@Component({
  selector: 'app-pr-list',
  standalone: true,
  imports: [
    CommonModule, FormsModule,
    MatTableModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule,
    MatTooltipModule, MatSelectModule, MatFormFieldModule, MatInputModule,
    MatChipsModule, MatSnackBarModule, MatBadgeModule,
    PrsWithRiskPipe
  ],
  templateUrl: './pr-list.component.html'
})
export class PrListComponent implements OnInit {
  prs = signal<PrDto[]>([]);
  loading = signal(false);
  reviewingPrId = signal<number | null>(null);
  error = signal<string | null>(null);

  // Filters
  searchText = '';
  filterAuthor = '';
  filterRiskLevel = '';
  filterStatus = 'active';

  displayedColumns = ['id', 'title', 'author', 'branch', 'created', 'risk', 'merge', 'actions'];
  lastUpdated = new Date().toISOString();

  filteredPrs = computed(() => {
    let list = this.prs();
    if (this.searchText) {
      const search = this.searchText.toLowerCase();
      list = list.filter(p =>
        p.title.toLowerCase().includes(search) ||
        p.author.toLowerCase().includes(search)
      );
    }
    if (this.filterAuthor) {
      list = list.filter(p => p.author === this.filterAuthor);
    }
    if (this.filterRiskLevel) {
      list = list.filter(p => p.riskLevel === this.filterRiskLevel);
    }
    return list;
  });

  uniqueAuthors = computed(() => [...new Set(this.prs().map(p => p.author))]);

  constructor(
    private api: ApiService,
    private router: Router,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    this.loadPrs();
  }

  loadPrs(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getActivePrs().subscribe({
      next: prs => {
        this.prs.set(prs);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.message);
        this.loading.set(false);
        this.snackBar.open(err.message, 'Dismiss', { duration: 5000, panelClass: ['snack-error'] });
      }
    });
  }

  runReview(prId: number, event: Event): void {
    event.stopPropagation();
    this.reviewingPrId.set(prId);
    this.api.runReview(prId).subscribe({
      next: result => {
        this.reviewingPrId.set(null);
        // Update the PR in list with risk info
        this.prs.update(list => list.map(p =>
          p.id === prId
            ? { ...p, riskScore: result.riskScore, riskLevel: result.riskLevel, mergeRecommendation: result.mergeRecommendation, reviewRun: true }
            : p
        ));
        this.snackBar.open(`Review complete! Risk: ${result.riskLevel} (${result.riskScore})`, 'View', {
          duration: 5000,
          panelClass: ['snack-success']
        }).onAction().subscribe(() => this.viewPr(prId));
      },
      error: err => {
        this.reviewingPrId.set(null);
        this.snackBar.open(err.message, 'Dismiss', { duration: 5000, panelClass: ['snack-error'] });
      }
    });
  }

  viewPr(prId: number): void {
    this.router.navigate(['/pr', prId]);
  }

  getRiskClass(level?: string): string {
    switch (level) {
      case 'CRITICAL': return 'badge-critical';
      case 'HIGH': return 'badge-high';
      case 'MEDIUM': return 'badge-medium';
      case 'LOW': return 'badge-low';
      default: return 'badge-none';
    }
  }

  getMergeClass(recommendation?: string): string {
    if (!recommendation) return 'text-gray-400';
    if (recommendation.includes('NOT SAFE')) return 'text-red-600 font-semibold';
    if (recommendation.includes('FIX BEFORE')) return 'text-orange-600 font-semibold';
    if (recommendation.includes('REVIEW')) return 'text-yellow-600';
    return 'text-green-600 font-semibold';
  }

  getMergeIcon(recommendation?: string): string {
    if (!recommendation) return 'help_outline';
    if (recommendation.includes('NOT SAFE')) return 'block';
    if (recommendation.includes('FIX BEFORE')) return 'warning';
    if (recommendation.includes('REVIEW')) return 'rate_review';
    return 'check_circle';
  }

  clearFilters(): void {
    this.searchText = '';
    this.filterAuthor = '';
    this.filterRiskLevel = '';
  }

  formatDate(date: string): string {
    return new Date(date).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }
}
