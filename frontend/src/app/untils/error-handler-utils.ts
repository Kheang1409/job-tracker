import { HttpErrorResponse } from "@angular/common/http";
import { Observable, throwError } from "rxjs";

export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly code?: string
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

export function handler(error: HttpErrorResponse): Observable<never> {
  const apiMessage = error.error?.detail ?? error.error?.message;
  const apiCode = error.error?.code;
  const validationMessages = error.error?.errors
    ? Object.values(error.error.errors)
      .flat()
      .filter((value): value is string => typeof value === 'string')
      .join(' ')
    : '';
  const message = typeof apiMessage === 'string' && apiMessage.trim()
    ? apiMessage
    : validationMessages
      ? validationMessages
    : error.status === 0
      ? 'The API is unavailable. Please try again shortly.'
      : `Request failed (${error.status}).`;

  return throwError(() => new ApiError(message, error.status, apiCode));
}

 
