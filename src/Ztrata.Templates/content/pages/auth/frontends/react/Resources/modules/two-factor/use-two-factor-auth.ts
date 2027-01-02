import { router } from '@inertiajs/react';

export async function getTwoFactorData<T>(path: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch(path, { headers: { Accept: 'application/json' }, signal });

  if (response.status === 401) {
    router.visit('/login');
  } else if (response.status === 403) {
    router.visit('/confirm-password?ReturnUrl=%2Fsettings%2Fsecurity');
  }

  if (!response.ok) {
    throw new Error('Two-factor settings are unavailable.');
  }

  return response.json();
}
