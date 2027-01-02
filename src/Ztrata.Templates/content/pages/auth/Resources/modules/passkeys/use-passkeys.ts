import { router } from '@inertiajs/react';
import { useState } from 'react';

type Problem = { errors?: Record<string, string[]> };

/** An error with a message that can be shown to the user. */
class PasskeyError extends Error {}

const isSupported =
  typeof window !== 'undefined' &&
  typeof window.PublicKeyCredential?.parseCreationOptionsFromJSON === 'function' &&
  typeof window.PublicKeyCredential.parseRequestOptionsFromJSON === 'function';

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

function getMessage(error: unknown): string {
  if (error instanceof PasskeyError) {
    return error.message;
  }

  if (error instanceof DOMException) {
    switch (error.name) {
      case 'NotAllowedError':
        return 'The request was cancelled or timed out.';
      case 'InvalidStateError':
        return 'This device already has a passkey for your account.';
    }
  }

  return 'Something went wrong. Try again.';
}

function usePasskeyRequest(run: () => Promise<void>) {
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string>();

  const start = async () => {
    setIsLoading(true);
    setError(undefined);

    try {
      await run();
    } catch (error) {
      setError(getMessage(error));
    } finally {
      setIsLoading(false);
    }
  };

  return { start, isLoading, error, isSupported, clearError: () => setError(undefined) };
}

/** Creates a passkey on this device, and adds it to the user's account. */
export function usePasskeyRegister(name: string, onSuccess: () => void) {
  return usePasskeyRequest(async () => {
    const options = await post<PublicKeyCredentialCreationOptionsJSON>('/settings/passkeys/options');
    const credential = (await navigator.credentials.create({
      publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options),
    })) as PublicKeyCredential;

    await post('/settings/passkeys', { name, credential: credential.toJSON() });
    onSuccess();
  });
}

/** Asks for a passkey, and opens the page that the server answers with. */
export function usePasskeyVerify(submitUrl: string, data: object = {}) {
  return usePasskeyRequest(async () => {
    const options = await post<PublicKeyCredentialRequestOptionsJSON>('/passkeys/options');
    const credential = (await navigator.credentials.get({
      publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options),
    })) as PublicKeyCredential;

    const { redirect } = await post<{ redirect: string }>(submitUrl, { ...data, credential: credential.toJSON() });
    router.visit(redirect);
  });
}
