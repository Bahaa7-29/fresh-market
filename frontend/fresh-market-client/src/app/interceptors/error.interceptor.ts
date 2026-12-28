import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);

  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      // إذا رجع 401 من أي طلب غير صفحة الدخول، بننظف الجلسة المنتهية وبنرجعه للـ login
      if (err.status === 401 && !req.url.includes('/auth/login')) {
        localStorage.removeItem('fresh-market-token');
        localStorage.removeItem('fresh-market-user');
        router.navigate(['/login'], { replaceUrl: true });
      }

      return throwError(() => err);
    })
  );
};