import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Role } from '../../shared/maintenance/maintenance-models';
import { AuthService } from './auth.service';
import { CityApi } from '../api/city-api';

/** roleGuard() = any signed-in user. roleGuard('Admin') = that role only; other roles go to their own home page. */
export function roleGuard(...roles: Role[]): CanActivateFn {
  return async (_route, state) => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const user = await auth.current();
    if (!user) return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url === '/dashboard' ? null : state.url } });
    if (roles.length && !roles.includes(user.role)) return router.createUrlTree(['/dashboard'], { queryParams: { denied: 1 } });
    return true;
  };
}

/** The sign-in page is only for people who are not signed in. */
export const guestGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return (await auth.current()) ? router.createUrlTree(['/dashboard']) : true;
};

/** Staff open the asset workflow. A public QR opens the report form for that asset. */
export const scanEntryGuard: CanActivateFn = async route => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const api = inject(CityApi);
  const user = await auth.current();
  if (!user) return true;
  const code = route.paramMap.get('code')!;
  if (user.role !== 'Technician') return router.createUrlTree(['/new-inspection'], { queryParams: { code } });
  try {
    const asset = await api.assetByCode(code);
    return router.createUrlTree(['/asset-details'], { queryParams: { id: asset.id } });
  } catch { return true; }
};
