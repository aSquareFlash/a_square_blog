import { HttpInterceptorFn } from '@angular/common/http';

const STORAGE_KEY = 'squareblog-auth-session';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (typeof localStorage === 'undefined') {
    return next(req);
  }

  const raw = localStorage.getItem(STORAGE_KEY);
  if (!raw) {
    return next(req);
  }

  try {
    const session = JSON.parse(raw) as { token?: string };
    if (!session.token) {
      return next(req);
    }

    return next(req.clone({
      setHeaders: {
        Authorization: `Bearer ${session.token}`
      }
    }));
  } catch {
    return next(req);
  }
};
