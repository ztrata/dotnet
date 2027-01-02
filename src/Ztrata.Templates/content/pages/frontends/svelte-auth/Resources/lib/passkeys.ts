import { router } from '@inertiajs/svelte';

type Problem = { errors?: Record<string, string[]> };

class PasskeyError extends Error {}

export function supportsPasskeys() {
  return typeof window !== 'undefined'
    && typeof window.PublicKeyCredential?.parseCreationOptionsFromJSON === 'function'
    && typeof window.PublicKeyCredential.parseRequestOptionsFromJSON === 'function';
}

async function post<T>(url: string, body: object = {}): Promise<T> {
  const response = await fetch(url, {
    method: 'POST',
    headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });

  if (response.status === 401) {
    router.visit('/login');
    throw new PasskeyError('Log in again to continue.');
  }
  if (response.status === 403) {
    const returnUrl = window.location.pathname + window.location.search;
    router.visit(`/confirm-password?ReturnUrl=${encodeURIComponent(returnUrl)}`);
    throw new PasskeyError('Confirm that it is you to continue.');
  }
  if (!response.ok) {
    const problem = (await response.json().catch(() => ({}))) as Problem;
    throw new PasskeyError(Object.values(problem.errors ?? {})[0]?.[0] ?? 'Something went wrong. Try again.');
  }

  return (response.status === 204 ? undefined : await response.json()) as T;
}

export function passkeyErrorMessage(error: unknown) {
  if (error instanceof PasskeyError) return error.message;
  if (error instanceof DOMException) {
    if (error.name === 'NotAllowedError') return 'The request was cancelled or timed out.';
    if (error.name === 'InvalidStateError') return 'This device already has a passkey for your account.';
  }
  return 'Something went wrong. Try again.';
}

export async function registerPasskey(name: string) {
  const options = await post<PublicKeyCredentialCreationOptionsJSON>('/settings/passkeys/options');
  const credential = await navigator.credentials.create({
    publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options),
  });
  if (!(credential instanceof PublicKeyCredential)) throw new PasskeyError('Passkey registration was cancelled.');
  await post('/settings/passkeys', { name, credential: credential.toJSON() });
}

export async function verifyPasskey(action: string, data: object) {
  const options = await post<PublicKeyCredentialRequestOptionsJSON>('/passkeys/options');
  const credential = await navigator.credentials.get({
    publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options),
  });
  if (!(credential instanceof PublicKeyCredential)) throw new PasskeyError('Passkey verification was cancelled.');
  const { redirect } = await post<{ redirect: string }>(action, { ...data, credential: credential.toJSON() });
  router.visit(redirect);
}
