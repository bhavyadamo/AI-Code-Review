import { Component, Inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatDialogRef, MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDividerModule } from '@angular/material/divider';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { ReviewIssueDto, ApplyFixesRequest, FileFixItem } from '../../models';

export interface FixPanelData {
  prId: number;
  branchName: string;
  issues: ReviewIssueDto[];
}

@Component({
  selector: 'app-fix-panel',
  standalone: true,
  imports: [
    CommonModule, FormsModule, MatDialogModule, MatButtonModule,
    MatIconModule, MatCheckboxModule, MatProgressSpinnerModule,
    MatSnackBarModule, MatDividerModule
  ],
  template: `
    <div class="flex flex-col h-full">
      <!-- Header -->
      <div class="flex items-center justify-between p-5 border-b border-gray-100">
        <div>
          <h2 class="text-lg font-bold text-gray-900 flex items-center gap-2">
            <mat-icon class="text-teal-600">build</mat-icon>
            Apply AI Fixes
          </h2>
          <p class="text-sm text-gray-500 mt-0.5">
            Select fixes to apply as a single commit to branch
            <span class="font-mono text-purple-700 bg-purple-50 px-1.5 py-0.5 rounded text-xs">{{ data.branchName }}</span>
          </p>
        </div>
        <button mat-icon-button (click)="close()">
          <mat-icon>close</mat-icon>
        </button>
      </div>

      <!-- Content -->
      <div class="flex-1 overflow-y-auto p-5">
        <!-- Select all -->
        <div class="flex items-center justify-between mb-4 pb-3 border-b border-gray-100">
          <div class="flex items-center gap-2">
            <mat-checkbox
              [(ngModel)]="selectAll"
              (change)="onSelectAll($event.checked)"
              color="primary">
              <span class="text-sm font-medium text-gray-700">Select All</span>
            </mat-checkbox>
          </div>
          <span class="text-xs text-gray-500">
            {{ selectedCount() }} / {{ data.issues.length }} fixes selected
          </span>
        </div>

        <!-- Issues list -->
        @for (issue of data.issues; track issue; let i = $index) {
          <div class="mb-4 rounded-xl border overflow-hidden" [ngClass]="getBorderClass(issue.severity)">
            <!-- Issue header -->
            <div class="flex items-start gap-3 p-4" [ngClass]="getHeaderBg(issue.severity)">
              <mat-checkbox
                [checked]="isSelected(i)"
                (change)="toggleSelection(i, $event.checked)"
                color="primary"
                class="mt-0.5">
              </mat-checkbox>
              <div class="flex-1 min-w-0">
                <div class="flex items-center gap-2 mb-1">
                  <span [ngClass]="getSeverityChip(issue.severity)">{{ issue.severity }}</span>
                  <span class="text-xs font-mono text-gray-500">{{ issue.fileName }}</span>
                </div>
                <p class="text-sm font-medium text-gray-800">{{ issue.description }}</p>
              </div>
            </div>

            <!-- Diff preview -->
            @if (isSelected(i) || showingDiff === i) {
              <div class="border-t border-gray-100">
                <div class="px-4 py-2 bg-gray-50 flex items-center justify-between">
                  <span class="text-xs font-semibold text-gray-600 uppercase tracking-wide">Fix Preview</span>
                  <button class="text-xs text-indigo-600 hover:underline" (click)="showingDiff = showingDiff === i ? -1 : i">
                    {{ showingDiff === i ? 'Hide' : 'Show' }} diff
                  </button>
                </div>
                @if (showingDiff === i) {
                  <div class="p-3">
                    @if (issue.suggestedFix) {
                      <div class="mb-2">
                        <span class="text-xs font-medium text-gray-500 block mb-1">Explanation:</span>
                        <p class="text-xs text-gray-700">{{ issue.suggestedFix }}</p>
                      </div>
                    }
                    @if (issue.fixedCode) {
                      <div class="code-block text-xs">{{ issue.fixedCode }}</div>
                    }
                  </div>
                }
              </div>
            }
          </div>
        }
      </div>

      <!-- Footer -->
      <div class="p-5 border-t border-gray-100 bg-gray-50">
        @if (applying()) {
          <div class="flex items-center gap-3 text-sm text-teal-700 mb-3">
            <mat-spinner diameter="20" color="accent"></mat-spinner>
            Applying fixes as a single commit...
          </div>
        }

        @if (result()) {
          <div class="mb-3 p-3 rounded-lg text-sm"
               [ngClass]="result()!.success ? 'bg-green-50 text-green-800 border border-green-200' : 'bg-red-50 text-red-800 border border-red-200'">
            <div class="flex items-center gap-2">
              <mat-icon style="font-size:18px;width:18px;height:18px;">{{ result()!.success ? 'check_circle' : 'error' }}</mat-icon>
              {{ result()!.message }}
              @if (result()!.commitId) {
                <span class="font-mono text-xs ml-1">(Push #{{ result()!.commitId }})</span>
              }
            </div>
          </div>
        }

        <div class="flex justify-end gap-3">
          <button class="btn-secondary" (click)="close()">Cancel</button>
          <button
            class="btn-success flex items-center gap-2"
            (click)="applyFixes()"
            [disabled]="selectedCount() === 0 || applying()">
            <mat-icon style="font-size:18px;width:18px;height:18px;">cloud_upload</mat-icon>
            Apply {{ selectedCount() }} Fix{{ selectedCount() !== 1 ? 'es' : '' }} as Commit
          </button>
        </div>
      </div>
    </div>
  `
})
export class FixPanelComponent {
  selectedIndices = signal<Set<number>>(new Set());
  applying = signal(false);
  result = signal<{ success: boolean; message: string; commitId?: string } | null>(null);
  showingDiff = -1;
  selectAll = false;

  constructor(
    public dialogRef: MatDialogRef<FixPanelComponent>,
    @Inject(MAT_DIALOG_DATA) public data: FixPanelData,
    private api: ApiService,
    private snackBar: MatSnackBar
  ) {}

  selectedCount(): number {
    return this.selectedIndices().size;
  }

  isSelected(i: number): boolean {
    return this.selectedIndices().has(i);
  }

  toggleSelection(i: number, checked: boolean): void {
    const set = new Set(this.selectedIndices());
    if (checked) set.add(i);
    else set.delete(i);
    this.selectedIndices.set(set);
    this.selectAll = set.size === this.data.issues.length;
  }

  onSelectAll(checked: boolean): void {
    if (checked) {
      this.selectedIndices.set(new Set(this.data.issues.map((_, i) => i)));
    } else {
      this.selectedIndices.set(new Set());
    }
  }

  applyFixes(): void {
    if (this.selectedCount() === 0) return;

    const fixes: FileFixItem[] = Array.from(this.selectedIndices())
      .map(i => this.data.issues[i])
      .filter(issue => issue.fixedCode && issue.originalCode)
      .map(issue => ({
        filePath: issue.fileName,
        originalContent: issue.originalCode,
        fixedContent: issue.fixedCode
      }));

    if (fixes.length === 0) {
      this.snackBar.open('Selected issues have no original/fixed code snippets — cannot apply', 'Dismiss', { duration: 4000 });
      return;
    }

    this.applying.set(true);
    this.result.set(null);

    const request: ApplyFixesRequest = {
      prId: this.data.prId,
      branchName: this.data.branchName,
      fixes
    };

    this.api.applyFixes(request).subscribe({
      next: res => {
        this.applying.set(false);
        this.result.set(res);
        if (res.success) {
          this.snackBar.open('Fixes applied successfully!', 'Close', { duration: 4000 });
        }
      },
      error: err => {
        this.applying.set(false);
        this.result.set({ success: false, message: err.message });
      }
    });
  }

  close(): void {
    this.dialogRef.close();
  }

  getBorderClass(severity: string): string {
    switch (severity) {
      case 'Critical': return 'border-red-200';
      case 'High': return 'border-orange-200';
      case 'Medium': return 'border-yellow-200';
      default: return 'border-blue-200';
    }
  }

  getHeaderBg(severity: string): string {
    switch (severity) {
      case 'Critical': return 'bg-red-50';
      case 'High': return 'bg-orange-50';
      case 'Medium': return 'bg-yellow-50';
      default: return 'bg-blue-50';
    }
  }

  getSeverityChip(severity: string): string {
    switch (severity) {
      case 'Critical': return 'chip-critical';
      case 'High': return 'chip-high';
      case 'Medium': return 'chip-medium';
      default: return 'chip-low';
    }
  }
}
