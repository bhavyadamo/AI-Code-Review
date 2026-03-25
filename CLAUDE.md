# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

### Backend (.NET 8)
```bash
cd backend && dotnet run --urls "http://localhost:5000"   # Start backend
cd backend && dotnet build                                 # Build
cd backend && dotnet test                                  # Tests (none currently)
```

### Frontend (Angular 17)
```bash
cd frontend && npm install    # Install dependencies
cd frontend && npm start      # Start dev server (http://localhost:4200) with proxy
cd frontend && npm run build  # Production build
cd frontend && npm test       # Karma/Jasmine unit tests
```

### Quick Start
- `start-backend.bat` — starts backend on port 5000
- `start-frontend.bat` — installs deps and starts frontend on port 4200

## Architecture

The app is a two-tier AI-powered code review platform that integrates with Azure DevOps to analyze pull requests using the Gemini AI API.

### Data Flow
1. **Frontend** (Angular) → `/api/*` (proxied via `proxy.conf.json`) → **Backend** (ASP.NET Core)
2. **Backend** fetches PR diffs from Azure DevOps API v7.0 using PAT auth
3. **AIReviewService** sends file content to Gemini (gemini-2.5-flash) and parses structured JSON responses
4. **ReviewOrchestrator** coordinates multi-file review, caches results in-memory, and posts inline comments back to Azure DevOps

### API Endpoints
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/health` | Health check |
| GET | `/api/prs` | List active PRs |
| GET | `/api/prs/{id}` | PR details |
| GET | `/api/prs/{id}/files` | Changed files |
| POST | `/api/review/{prId}/run` | Run AI review |
| GET | `/api/review/{prId}/risk` | Risk assessment |
| GET | `/api/review/{prId}/rca` | Root cause analysis |
| GET | `/api/comments/{prId}` | PR comments (AI + manual) |
| DELETE | `/api/comments/{prId}/{threadId}/{commentId}` | Delete comment |
| POST | `/api/fixes/suggest` | AI fix suggestion |
| POST | `/api/fixes/apply` | Apply fix as commit |
| POST | `/api/fixes/guidance` | Step-by-step implementation guidance |

### Key Design Decisions

**ReviewOrchestrator** (`backend/Services/ReviewOrchestrator.cs`) is the core orchestration layer:
- Enforces 3.5s delay between Gemini requests (rate limit: 20 req/min)
- Caps review at 10 files, 8000 chars per file
- Uses `SemaphoreSlim` to prevent concurrent reviews of the same PR
- In-memory cache (`_reviewCache` dict) — swap for Redis in production
- Risk scoring: Critical=10, High=6, Medium=3, Low=1 pts → CRITICAL≥30, HIGH≥20, MEDIUM≥10, LOW>0

**AIReviewService** (`backend/Services/AIReviewService.cs`):
- Temperature 0.1 for deterministic outputs
- Strips markdown code fences from Gemini responses before JSON parsing
- Retries up to 3 times; respects 429 rate limit with 60s backoff
- `GenerateImplementationGuidanceAsync(GuidanceRequest)` returns `GuidanceDto` with `Overview`, `Steps[]`, and `BestPractice` — falls back to raw response if JSON parse fails

**AzureDevOpsService** (`backend/Services/AzureDevOpsService.cs`):
- Blocks fix commits to protected branches: `main`, `master`, `develop`
- Auto-resolves AI comment threads when fixes are applied

### Models
Backend DTOs live in `backend/Models/`. Key addition:
- `GuidanceDto` / `GuidanceRequest` — structured step-by-step guidance for fixing a specific code issue (overview, ordered steps, best practice note)

### Frontend Pages
- `pages/pr-list/` — dashboard listing active PRs with risk badges
- `pages/pr-detail/` — tabbed view: review issues, comments, RCA, risk assessment
- `pages/fix-panel/` — dialog for previewing and applying AI-suggested fixes
- `pages/knowledge-insights/` — aggregated engineering pattern insights

All pages are lazy-loaded via `app.routes.ts`. The single `api.service.ts` wraps all HTTP calls, including `getGuidance(request: GuidanceRequest)` added for the guidance endpoint.

### File Exclusions (not reviewed by AI)
Images, PDFs, minified files, lock files, `.json`, `.md`, `.csproj`, `.sln`, `.gitignore`, `.editorconfig`.

## Configuration
All secrets live in `backend/appsettings.json` (Azure DevOps PAT, Gemini API key). Azure DevOps repo is `AI-POC` (org: `inatech`, project: `Techoil`). The AI model is `gemini-2.5-flash`. CORS allows `localhost:4200` and `localhost:4201`.
