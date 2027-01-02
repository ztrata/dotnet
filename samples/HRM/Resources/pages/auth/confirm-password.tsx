import { Form, Head } from '@inertiajs/react';
import { PasswordInput } from '@/components/forms/password-input';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Label } from '@/components/ui/label';
import { Spinner } from '@/components/ui/spinner';
import { PasskeyVerify } from '@/modules/passkeys/passkey-verify';

type Props = {
  returnUrl: string;
  hasPasskeys: boolean;
};

export default function ConfirmPassword({ returnUrl, hasPasskeys }: Props) {
  return (
    <>
      <Head title="Confirm password" />
      {hasPasskeys && (
        <PasskeyVerify
          action="/passkeys/confirm"
          data={{ returnUrl }}
          label="Confirm with passkey"
          loadingLabel="Confirming..."
          separator="Or confirm with password"
        />
      )}
      <Form
        action="/confirm-password"
        method="post"
        transform={(data) => ({ ...data, returnUrl })}
        resetOnError={['password']}
        resetOnSuccess={['password']}
      >
        {({ processing, errors }) => (
          <div className="space-y-6">
            <Field invalid={!!errors.password}>
              <Label htmlFor="password">Password</Label>
              <PasswordInput
                id="password"
                name="password"
                placeholder="Password"
                autoComplete="current-password"
                autoFocus
                required
              />

              <FieldError>{errors.password}</FieldError>
            </Field>

            <div className="flex items-center">
              <Button
                className="w-full"
                disabled={processing}
                data-test="confirm-password-button"
              >
                {processing && <Spinner />}
                Confirm password
              </Button>
            </div>
          </div>
        )}
      </Form>
    </>
  );
}

ConfirmPassword.layout = {
  title: 'Confirm password',
  description:
    'This is a secure area of the application. Please confirm your password before continuing.',
};
