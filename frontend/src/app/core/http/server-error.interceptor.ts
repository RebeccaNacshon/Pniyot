import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Notifier } from '../notifier';

export const serverErrorInterceptor: HttpInterceptorFn = (request, next) => {
  const notifier = inject(Notifier);
  return next(request).pipe(
    catchError((error: unknown) => {
      const isServerFailure =
        error instanceof HttpErrorResponse && (error.status === 0 || error.status >= 500);
      if (isServerFailure && request.method !== 'GET') {
        const traceId = (error.error as { traceId?: string } | null)?.traceId;
        notifier.error(
          error.status === 0
            ? 'אין חיבור לשרת.'
            : `השרת לא הצליח להשלים את הפעולה.${traceId ? ` מזהה לתמיכה: ${traceId}` : ''}`,
        );
      }
      return throwError(() => error);
    }),
  );
};
