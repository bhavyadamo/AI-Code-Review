import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import {
  ApiResponse, PrDto, ReviewResultDto, RcaDetailsDto,
  RiskAssessmentDto, CommentsResponse, FixSuggestionDto,
  FixSuggestionRequest, ApplyFixesRequest, ApplyFixesResponse,
  GuidanceRequest, GuidanceDto
} from '../models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly baseUrl = '/api';

  constructor(private http: HttpClient) {}

  // ─── Pull Requests ─────────────────────────────────────────────────────────

  getActivePrs(): Observable<PrDto[]> {
    return this.http.get<ApiResponse<PrDto[]>>(`${this.baseUrl}/prs`).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  getPrById(id: number): Observable<PrDto> {
    return this.http.get<ApiResponse<PrDto>>(`${this.baseUrl}/prs/${id}`).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  getChangedFiles(prId: number): Observable<string[]> {
    return this.http.get<ApiResponse<string[]>>(`${this.baseUrl}/prs/${prId}/files`).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  // ─── Reviews ───────────────────────────────────────────────────────────────

  runReview(prId: number): Observable<ReviewResultDto> {
    return this.http.post<ApiResponse<ReviewResultDto>>(`${this.baseUrl}/review/${prId}/run`, {}).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  getCachedReview(prId: number): Observable<ReviewResultDto | null> {
    return this.http.get<ApiResponse<ReviewResultDto | null>>(`${this.baseUrl}/review/${prId}/result`).pipe(
      map(r => r.data),
      catchError(() => [null])
    );
  }

  getRiskAssessment(prId: number): Observable<RiskAssessmentDto> {
    return this.http.get<ApiResponse<RiskAssessmentDto>>(`${this.baseUrl}/review/${prId}/risk`).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  getRca(prId: number): Observable<RcaDetailsDto> {
    return this.http.get<ApiResponse<RcaDetailsDto>>(`${this.baseUrl}/review/${prId}/rca`).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  // ─── Comments ──────────────────────────────────────────────────────────────

  getComments(prId: number): Observable<CommentsResponse> {
    return this.http.get<ApiResponse<CommentsResponse>>(`${this.baseUrl}/comments/${prId}`).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  deleteComment(prId: number, threadId: number, commentId: number): Observable<void> {
    return this.http.delete<any>(`${this.baseUrl}/comments/${prId}/${threadId}/${commentId}`).pipe(
      map(() => void 0),
      catchError(this.handleError)
    );
  }

  // ─── Fixes ─────────────────────────────────────────────────────────────────

  suggestFix(request: FixSuggestionRequest): Observable<FixSuggestionDto> {
    return this.http.post<ApiResponse<FixSuggestionDto>>(`${this.baseUrl}/fixes/suggest`, request).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  getGuidance(request: GuidanceRequest): Observable<GuidanceDto> {
    return this.http.post<ApiResponse<GuidanceDto>>(`${this.baseUrl}/fixes/guidance`, request).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  applyFixes(request: ApplyFixesRequest): Observable<ApplyFixesResponse> {
    return this.http.post<ApiResponse<ApplyFixesResponse>>(`${this.baseUrl}/fixes/apply`, request).pipe(
      map(r => r.data),
      catchError(this.handleError)
    );
  }

  // ─── Error handler ─────────────────────────────────────────────────────────

  private handleError(error: HttpErrorResponse): Observable<never> {
    let message = 'An unexpected error occurred';
    if (error.error?.message) {
      message = error.error.message;
    } else if (error.status === 0) {
      message = 'Cannot connect to server. Make sure the backend is running.';
    } else if (error.status === 404) {
      message = 'Resource not found';
    } else if (error.status >= 500) {
      message = 'Server error. Please try again later.';
    }
    return throwError(() => new Error(message));
  }
}
