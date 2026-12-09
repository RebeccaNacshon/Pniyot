import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../api-config';
import { AuthService } from './auth-service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const token = auth.token();
  // The token is only for our own API. It must never be sent to another address, such as a font or a script host.
  const toOwnApi = request.url.startsWith(inject(API_BASE_URL));
  const authorized =
    token && toOwnApi
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      // The token expired or is no longer valid: go back to the login page.
      // auth.token() is read again: when several calls fail together, only the first one logs out.
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        toOwnApi &&
        token &&
        auth.token()
      ) {
        auth.logout();
        if (!router.url.startsWith('/login')) {
          router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
        }
      }
      return throwError(() => error);
    }),
  );
};
