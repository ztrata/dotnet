import { Form, Head, setLayoutProps } from '@inertiajs/react';
import { useState } from 'react';
import { TextLink } from '@/components/text-link';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { AuthenticationCodeInput, isCompleteCode } from '@/modules/two-factor/authentication-code-input';

export default function TwoFactorChallenge() {
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);
  const [code, setCode] = useState<string[]>([]);
  const [recoveryCode, setRecoveryCode] = useState('');

  setLayoutProps({
    title: useRecoveryCode ? 'Recovery code' : 'Authentication code',
    description: useRecoveryCode
      ? 'Enter one of your unused recovery codes.'
      : 'Enter the six-digit code from your authenticator app.',
  });

  return (
    <>
      <Head title="Two-factor authentication" />
      <Form
        action="/two-factor/login"
        method="post"
        transform={() => useRecoveryCode ? { recoveryCode: recoveryCode.trim() } : { code: code.join('') }}
        className="space-y-4"
        onError={() => {
          setCode([]);
          setRecoveryCode('');
        }}
      >
        {({ errors, processing, clearErrors }) => (
          <>
            {useRecoveryCode ? (
              <Field invalid={!!errors.recoveryCode}>
                <Label htmlFor="recovery-code">Recovery code</Label>
                <Input
                  id="recovery-code"
                  name="recoveryCode"
                  value={recoveryCode}
                  onChange={(event) => setRecoveryCode(event.target.value)}
                  autoComplete="off"
                  spellCheck={false}
                  aria-describedby={errors.recoveryCode ? 'recovery-code-error' : undefined}
                  maxLength={32}
                  autoFocus
                  required
                  disabled={processing}
                />
                <FieldError id="recovery-code-error">{errors.recoveryCode}</FieldError>
              </Field>
            ) : (
              <AuthenticationCodeInput value={code} onChange={setCode} error={errors.code} disabled={processing} />
            )}

            <Button
              type="submit"
              className="w-full"
              disabled={processing || (useRecoveryCode ? !recoveryCode.trim() : !isCompleteCode(code))}
            >
              Continue
            </Button>

            <div className="flex flex-wrap justify-center gap-x-4 gap-y-2 text-sm">
              <button
                type="button"
                className="cursor-pointer underline underline-offset-4"
                disabled={processing}
                onClick={() => {
                  setUseRecoveryCode(!useRecoveryCode);
                  setCode([]);
                  setRecoveryCode('');
                  clearErrors();
                }}
              >
                {useRecoveryCode ? 'Use an authentication code' : 'Use a recovery code'}
              </button>
              <TextLink href="/login">Back to login</TextLink>
            </div>
          </>
        )}
      </Form>
    </>
  );
}
