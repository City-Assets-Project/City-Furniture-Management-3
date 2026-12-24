import type { Role, OrderStatus } from './maintenance-models';

/** The QR is data, not a destination. Never navigate to the scanned URL itself. */
export function parseAssetCode(raw: string): string | null {
  let value = raw.trim();
  try {
    if (/^https?:\/\//i.test(value)) {
      const url = new URL(value);
      const match = /^\/assets\/scan\/([^/]+)\/?$/i.exec(url.pathname);
      if (!match) return null;
      value = decodeURIComponent(match[1]);
    }
  } catch { return null; }
  value = value.toUpperCase();
  return /^[A-Z]{2,5}-\d{6}$/.test(value) ? value : null;
}

export function availableActions(role: Role, status: OrderStatus, owns: boolean): string[] {
  if (role === 'Admin' && status === 'Open') return ['assign', 'cancel'];
  if (role === 'Admin' && status === 'Assigned') return ['cancel'];
  if (role === 'Technician' && owns && status === 'Assigned') return ['start'];
  if (role === 'Technician' && owns && status === 'InProgress') return ['complete'];
  if ((role === 'Admin' || role === 'Inspector') && status === 'Completed') return ['verify', 'reopen'];
  return [];
}

export function localDateTime(daysFromNow = 7): string {
  const date = new Date();
  date.setDate(date.getDate() + daysFromNow);
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return local.toISOString().slice(0, 16);
}

/** Where to go after sign-in: only a path inside this app. The route guards then check the role. */
export function safeReturnUrl(value: string | null): string {
  return value && /^\/(?![\/\\])[^\\\s]*$/.test(value) && !/^\/login(?:[/?#]|$)/i.test(value) ? value : '/dashboard';
}
