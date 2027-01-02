import { Form, Head } from '@inertiajs/react';
import { PasswordInput } from '@/components/forms/password-input';
import { TextLink } from '@/components/text-link';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Label } from '@/components/ui/label';
import { Spinner } from '@/components/ui/spinner';

type Props = {
  token: string | null;
};

export default function ResetPassword({ token }: Props) {
  return (
    <>
      <Head title="Reset password" />

      {token ? (
        <Form
          action="/reset-password"
          method="post"
          transform={(data) => ({ ...data, token })}
          resetOnSuccess={['password']}
        >
          {({ processing, errors }) => (
            <div className="grid gap-4">
              <Field invalid={!!errors.password} className="gap-1">
                <Label htmlFor="password">Password</Label>
                <PasswordInput
                  id="password"
                  name="password"
                  autoComplete="new-password"
                  className="mt-1 block w-full"
                  autoFocus
                  placeholder="Password"
                  required
                />
                <FieldError>{errors.password}</FieldError>
              </Field>

              {(errors.token ?? errors['']) && (
                <Field invalid>
                  <FieldError>{errors.token ?? errors['']}</FieldError>
                </Field>
              )}
              <Button
                type="submit"
                className="mt-4 w-full"
                disabled={processing}
                data-test="reset-password-button"
              >
                {processing && <Spinner />}
                Reset password
              </Button>
            </div>
          )}
        </Form>
      ) : (
        <TextLink href="/forgot-password">Request a new password reset link</TextLink>
      )}
    </>
  );
}

ResetPassword.layout = {
  title: 'Reset password',
  description: 'Please enter your new password below',
};
