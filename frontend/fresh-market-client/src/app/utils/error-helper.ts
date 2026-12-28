import { HttpErrorResponse } from '@angular/common/http';

export function extractErrorMessage(
  err: unknown,
  fallback = 'Something went wrong. Please try again.'
): string {
  if (!(err instanceof HttpErrorResponse)) {
    return fallback;
  }

  // السيرفر طافي أو في مشكلة بالاتصال
  if (err.status === 0) {
    return 'Cannot connect to the server. Please make sure the backend API is running.';
  }

  const body = err.error;

  // استخراج أول رسالة تحقق من أخطاء .NET ModelState
  if (body?.errors && typeof body.errors === 'object') {
    const firstField = Object.keys(body.errors)[0];
    const messages = body.errors[firstField];
    if (Array.isArray(messages) && messages.length > 0) {
      return messages[0];
    }
  }

  // رسالة خطأ مخصصة من الباك إند مثل { message: "..." }
  if (typeof body?.message === 'string' && body.message.trim()) {
    return body.message;
  }

  if (typeof body === 'string' && body.trim()) {
    return body;
  }

  switch (err.status) {
    case 400:
      return 'Invalid request data. Please check your inputs.';
    case 401:
      return 'Invalid username or password, or your session has expired.';
    case 403:
      return 'You do not have permission to perform this action.';
    case 404:
      return 'The requested item was not found.';
    case 409:
      return 'This record conflicts with existing data.';
    case 500:
      return 'Server error occurred. Please try again shortly.';
    default:
      return fallback;
  }
}