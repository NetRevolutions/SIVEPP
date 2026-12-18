import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../auth/auth-service';
import { Notifier } from '../ui/notifier';
import { problemMessage } from './problem';

/** Adjunta el token JWT a las llamadas hacia la API. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).token;
  return token && req.url.startsWith('/api/')
    ? next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }))
    : next(req);
};

/**
 * Manejo centralizado de errores HTTP: muestra el mensaje del backend y,
 * si la sesión expiró (401 fuera del login), cierra sesión y vuelve al login.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const notifier = inject(Notifier);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const isLogin = req.url.endsWith('/api/auth/login');
      if (error.status === 401 && !isLogin) {
        notifier.error('Tu sesión expiró. Ingresa nuevamente.');
        auth.logout();
      } else if (error.status === 403) {
        notifier.error('No tienes permisos para realizar esta operación.');
      } else {
        notifier.error(problemMessage(error));
      }
      return throwError(() => error);
    }),
  );
};
