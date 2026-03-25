export interface PrDto {
  id: number;
  title: string;
  author: string;
  sourceBranch: string;
  targetBranch: string;
  createdDate: string;
  status: string;
  description?: string;
  riskScore?: number;
  riskLevel?: string;
  mergeRecommendation?: string;
  reviewRun: boolean;
}

export interface ReviewIssueDto {
  fileName: string;
  lineNumber: number;
  severity: 'Critical' | 'High' | 'Medium' | 'Low';
  description: string;
  rootCause: string;
  impact: string;
  suggestedFix: string;
  originalCode: string;
  fixedCode: string;
  preventionGuideline: string;
  source?: 'AI' | 'SonarQube' | 'Both';
  ruleKey?: string;
}

export interface ReviewResultDto {
  summary: string;
  riskScore: number;
  riskLevel: string;
  mergeRecommendation: string;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  issues: ReviewIssueDto[];
  rca?: RcaDetailsDto;
  sonarQubeCount?: number;
  aiCount?: number;
}

export interface RcaDetailsDto {
  totalIssues: number;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  riskScore: number;
  riskLevel: string;
  aiSummary: string;
  primaryCauses: string[];
  mergeRecommendation: string;
}

export interface CommentDto {
  id: number;
  threadId: number;
  author: string;
  content: string;
  filePath?: string;
  line?: number;
  isAI: boolean;
  publishedDate: string;
  threadStatus?: string;
}

export interface CommentsResponse {
  all: CommentDto[];
  ai: CommentDto[];
  manual: CommentDto[];
  totalCount: number;
  aiCount: number;
  manualCount: number;
}

export interface FixSuggestionDto {
  originalCode: string;
  fixedCode: string;
  explanation: string;
  filePath: string;
}

export interface FixSuggestionRequest {
  filePath: string;
  codeSnippet: string;
  issueDescription: string;
}

export interface ApplyFixesRequest {
  prId: number;
  branchName: string;
  fixes: FileFixItem[];
}

export interface FileFixItem {
  filePath: string;
  originalContent: string;
  fixedContent: string;
}

export interface ApplyFixesResponse {
  success: boolean;
  message: string;
  commitId?: string;
}

export interface RiskAssessmentDto {
  prId: number;
  riskScore: number;
  riskLevel: string;
  mergeRecommendation: string;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  reasoning: string;
}

export interface GuidanceRequest {
  fileName: string;
  severity: string;
  issueDescription: string;
  suggestedFix: string;
  originalCode?: string;
}

export interface GuidanceDto {
  overview: string;
  steps: string[];
  bestPractice: string;
}

export interface ApiResponse<T> {
  success: boolean;
  data: T;
  message?: string;
  count?: number;
}

export type SeverityLevel = 'Critical' | 'High' | 'Medium' | 'Low';
export type RiskLevel = 'CRITICAL' | 'HIGH' | 'MEDIUM' | 'LOW' | 'NONE';
