import { HttpErrorResponse } from '@angular/common/http';

export interface ProblemDetails {
  readonly status?: number;
  readonly title?: string;
  readonly detail?: string;
  readonly traceId?: string;
  readonly errors?: Record<string, string[]>;
  readonly [extension: string]: unknown;
}

export interface ApiError {
  readonly status: number;
  readonly message: string;
  readonly problem: ProblemDetails | null;
}

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: 0, message: 'משהו השתבש. נסו שוב.', problem: null };
  }

  if (error.status === 0) {
    return { status: 0, message: 'אין חיבור לשרת. בדקו את החיבור ונסו שוב.', problem: null };
  }

  const problem = isProblem(error.error) ? error.error : null;
  const validation = problem?.errors ? Object.values(problem.errors).flat().join(' ') : '';
  const message =
    validation || problem?.detail || problem?.title || `הבקשה נכשלה (${error.status}).`;
  return { status: error.status, message, problem };
}

function isProblem(body: unknown): body is ProblemDetails {
  return typeof body === 'object' && body !== null && ('title' in body || 'status' in body);
}
