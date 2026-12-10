import { HttpErrorResponse } from '@angular/common/http';

/** The parts of an API error the screens show: a readable message and the id support can search the logs for. */
export class ApiError {
  constructor(
    readonly status: number,
    readonly message: string,
    readonly correlationId: string | null,
    readonly fieldErrors: Record<string, string[]>,
  ) {}

  /** Turns any HTTP failure into an ApiError. The API answers errors as ProblemDetails JSON. */
  static from(error: unknown): ApiError {
    if (!(error instanceof HttpErrorResponse)) {
      return new ApiError(0, 'Something went wrong. Please try again.', null, {});
    }

    if (error.status === 0) {
      return new ApiError(0, 'The server could not be reached. Check your connection and try again.', null, {});
    }

    const problem = (error.error ?? {}) as { title?: string; correlationId?: string; errors?: Record<string, string[]> };
    const message = error.status >= 500 ? 'The server had a problem. Please try again.' : (problem.title ?? 'The request failed.');
    return new ApiError(error.status, message, problem.correlationId ?? null, problem.errors ?? {});
  }
}
