import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatTabsModule } from '@angular/material/tabs';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { ApiService } from '../../services/api.service';
import {
  PrDto, ReviewResultDto, CommentsResponse, CommentDto,
  ReviewIssueDto, FixSuggestionDto, FixSuggestionRequest,
  GuidanceDto, GuidanceRequest
} from '../../models';
import { FixPanelComponent } from '../fix-panel/fix-panel.component';

@Component({
  selector: 'app-pr-detail',
  standalone: true,
  imports: [
    CommonModule, FormsModule, RouterLink,
    MatTabsModule, MatIconModule, MatButtonModule, MatProgressSpinnerModule,
    MatTooltipModule, MatChipsModule, MatSnackBarModule,
    MatDialogModule, MatCardModule, MatDividerModule
  ],
  templateUrl: './pr-detail.component.html'
})
export class PrDetailComponent implements OnInit {
  prId = signal(0);
  pr = signal<PrDto | null>(null);
  review = signal<ReviewResultDto | null>(null);
  comments = signal<CommentsResponse | null>(null);

  loadingPr = signal(false);
  loadingReview = signal(false);
  loadingComments = signal(false);
  suggestingFix = signal<string | null>(null);
  error = signal<string | null>(null);

  activeTab = signal(0);
  selectedIssues = signal<ReviewIssueDto[]>([]);
  fixSuggestions = signal<Map<number, FixSuggestionDto>>(new Map());
  guidanceResults = signal<Map<number, GuidanceDto>>(new Map());
  askingGuidance = signal<string | null>(null);

  // Grouped issues
  issuesBySeverity = computed(() => {
    const issues = this.review()?.issues ?? [];
    return {
      Critical: issues.filter(i => i.severity === 'Critical'),
      High: issues.filter(i => i.severity === 'High'),
      Medium: issues.filter(i => i.severity === 'Medium'),
      Low: issues.filter(i => i.severity === 'Low')
    };
  });

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private api: ApiService,
    private snackBar: MatSnackBar,
    private dialog: MatDialog
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.prId.set(id);
    this.loadPr();
    this.loadCachedReview();
  }

  loadPr(): void {
    this.loadingPr.set(true);
    this.api.getPrById(this.prId()).subscribe({
      next: pr => {
        this.pr.set(pr);
        this.loadingPr.set(false);
        this.loadComments();
      },
      error: err => {
        this.error.set(err.message);
        this.loadingPr.set(false);
      }
    });
  }

  loadCachedReview(): void {
    this.api.getCachedReview(this.prId()).subscribe({
      next: result => {
        if (result) this.review.set(result);
      },
      error: () => {}
    });
  }

  runReview(): void {
    this.loadingReview.set(true);
    this.api.runReview(this.prId()).subscribe({
      next: result => {
        this.review.set(result);
        this.loadingReview.set(false);
        this.snackBar.open('AI Review completed!', 'Close', { duration: 3000 });
      },
      error: err => {
        this.loadingReview.set(false);
        this.snackBar.open(`Review failed: ${err.message}`, 'Dismiss', { duration: 5000 });
      }
    });
  }

  loadComments(): void {
    this.loadingComments.set(true);
    this.api.getComments(this.prId()).subscribe({
      next: data => {
        this.comments.set(data);
        this.loadingComments.set(false);
      },
      error: () => this.loadingComments.set(false)
    });
  }

  deletingCommentId = signal<number | null>(null);

  deleteComment(threadId: number, commentId: number, isAi: boolean): void {
    this.deletingCommentId.set(commentId);
    this.api.deleteComment(this.prId(), threadId, commentId).subscribe({
      next: () => {
        this.deletingCommentId.set(null);
        this.comments.update(c => {
          if (!c) return c;
          const newAi = c.ai.filter((x: any) => x.id !== commentId);
          const newManual = c.manual.filter((x: any) => x.id !== commentId);
          return {
            ...c,
            ai: newAi,
            manual: newManual,
            all: c.all.filter((x: any) => x.id !== commentId),
            totalCount: newAi.length + newManual.length,
            aiCount: newAi.length,
            manualCount: newManual.length
          };
        });
        this.snackBar.open('Comment deleted.', 'Close', { duration: 3000 });
      },
      error: () => {
        this.deletingCommentId.set(null);
        this.snackBar.open('Failed to delete comment.', 'Dismiss', { duration: 4000 });
      }
    });
  }

  suggestFix(issue: ReviewIssueDto, index: number): void {
    this.suggestingFix.set(`${index}`);
    const request: FixSuggestionRequest = {
      filePath: issue.fileName,
      codeSnippet: issue.fixedCode || issue.description,
      issueDescription: issue.description
    };
    this.api.suggestFix(request).subscribe({
      next: fix => {
        this.suggestingFix.set(null);
        const map = new Map(this.fixSuggestions());
        map.set(index, fix);
        this.fixSuggestions.set(map);
        this.snackBar.open('Fix suggestion generated!', 'Close', { duration: 3000 });
      },
      error: err => {
        this.suggestingFix.set(null);
        this.snackBar.open(`Fix suggestion failed: ${err.message}`, 'Dismiss', { duration: 4000 });
      }
    });
  }

  askAI(issue: ReviewIssueDto, index: number): void {
    this.askingGuidance.set(`${index}`);
    const request: GuidanceRequest = {
      fileName: issue.fileName,
      severity: issue.severity,
      issueDescription: issue.description,
      suggestedFix: issue.suggestedFix,
      originalCode: issue.originalCode
    };
    this.api.getGuidance(request).subscribe({
      next: guidance => {
        this.askingGuidance.set(null);
        const map = new Map(this.guidanceResults());
        map.set(index, guidance);
        this.guidanceResults.set(map);
      },
      error: err => {
        this.askingGuidance.set(null);
        this.snackBar.open(`Failed to get guidance: ${err.message}`, 'Dismiss', { duration: 4000 });
      }
    });
  }

  copiedKey = signal<string | null>(null);

  copyCode(code: string, key: string): void {
    navigator.clipboard.writeText(code).then(() => {
      this.copiedKey.set(key);
      setTimeout(() => this.copiedKey.set(null), 2000);
    });
  }

  reRunReview(): void {
    this.review.set(null);
    this.fixSuggestions.set(new Map());
    this.guidanceResults.set(new Map());
    this.runReview();
    this.loadComments();
  }

  openFixPanel(): void {
    const issuesWithFixes = this.review()?.issues.filter(i => i.fixedCode && i.originalCode) ?? [];
    this.dialog.open(FixPanelComponent, {
      width: '90vw',
      maxWidth: '900px',
      maxHeight: '90vh',
      data: {
        prId: this.prId(),
        branchName: this.pr()?.sourceBranch ?? '',
        issues: issuesWithFixes
      }
    });
  }

  expandedIssues = signal<Set<number>>(new Set());

  toggleIssue(idx: number): void {
    const set = new Set(this.expandedIssues());
    if (set.has(idx)) set.delete(idx);
    else set.add(idx);
    this.expandedIssues.set(set);
  }

  isExpanded(idx: number): boolean {
    return this.expandedIssues().has(idx);
  }

  getIssueIndex(issue: ReviewIssueDto): number {
    return this.review()?.issues.indexOf(issue) ?? -1;
  }

  getSourceBadgeClass(source?: string): string {
    switch (source) {
      case 'SonarQube': return 'bg-blue-100 text-blue-800 border border-blue-200';
      case 'Both':      return 'bg-purple-100 text-purple-800 border border-purple-200';
      default:          return '';
    }
  }

  getSourceLabel(source?: string): string {
    switch (source) {
      case 'SonarQube': return 'SonarQube';
      case 'Both':      return 'AI + SonarQube';
      default:          return 'Gemini AI';
    }
  }

  getSeverityClass(severity: string): string {
    switch (severity) {
      case 'Critical': return 'chip-critical';
      case 'High': return 'chip-high';
      case 'Medium': return 'chip-medium';
      case 'Low': return 'chip-low';
      default: return 'chip-low';
    }
  }

  getSeverityBorderClass(severity: string): string {
    switch (severity) {
      case 'Critical': return 'border-l-4 border-red-400';
      case 'High': return 'border-l-4 border-orange-400';
      case 'Medium': return 'border-l-4 border-yellow-400';
      case 'Low': return 'border-l-4 border-blue-400';
      default: return '';
    }
  }

  getRiskBadgeClass(level?: string): string {
    switch (level) {
      case 'CRITICAL': return 'bg-red-100 text-red-800 border border-red-200';
      case 'HIGH': return 'bg-orange-100 text-orange-800 border border-orange-200';
      case 'MEDIUM': return 'bg-yellow-100 text-yellow-800 border border-yellow-200';
      case 'LOW': return 'bg-blue-100 text-blue-800 border border-blue-200';
      default: return 'bg-green-100 text-green-800 border border-green-200';
    }
  }

  getMergeClass(rec?: string): string {
    if (!rec) return 'bg-gray-100 text-gray-600';
    if (rec.includes('NOT SAFE')) return 'bg-red-100 text-red-800';
    if (rec.includes('FIX BEFORE')) return 'bg-orange-100 text-orange-800';
    if (rec.includes('REVIEW')) return 'bg-yellow-100 text-yellow-800';
    return 'bg-green-100 text-green-800';
  }

  formatDate(date: string): string {
    return new Date(date).toLocaleDateString('en-US', {
      month: 'short', day: 'numeric', year: 'numeric',
      hour: '2-digit', minute: '2-digit'
    });
  }

  goBack(): void {
    this.router.navigate(['/dashboard']);
  }

  get totalIssues(): number {
    return this.review()?.issues.length ?? 0;
  }
}
