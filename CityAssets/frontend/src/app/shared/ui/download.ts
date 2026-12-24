import { HttpErrorResponse } from '@angular/common/http';

export function download(file: Blob, name: string): void {
  const url = URL.createObjectURL(file);
  const link = document.createElement('a');
  link.href = url;
  link.download = name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 10_000);
}

/** With responseType 'blob' the error body is a Blob too. This turns it back into ProblemDetails for describeError(). */
export async function readBlobError(error: unknown): Promise<unknown> {
  if (!(error instanceof HttpErrorResponse) || !(error.error instanceof Blob)) return error;
  try {
    return new HttpErrorResponse({ error: JSON.parse(await error.error.text()), status: error.status, statusText: error.statusText, url: error.url ?? undefined });
  } catch { return error; }
}
