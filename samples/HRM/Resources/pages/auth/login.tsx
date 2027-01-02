import { Form, Head } from '@inertiajs/react';
import { PasswordInput } from '@/components/forms/password-input';
import { TextLink } from '@/components/text-link';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Field, FieldError } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Spinner } from '@/components/ui/spinner';
import { PasskeyVerify } from '@/modules/passkeys/passkey-verify';

type Props = {
  status?: string;
};

export default function Login({ status }: Props) {
  return (
    <>
      <Head title="Log in" />
      <PasskeyVerify />
      <Form
        action="/login"
        method="post"
        transform={(data) => ({ ...data, remember: data.remember === 'true' })}
        resetOnError={['password']}
        resetOnSuccess={['password']}
        className="flex flex-col gap-6"
      >
        {({ processing, errors }) => (
          <>
            <div className="grid gap-4">
              <Field invalid={!!errors.email} className="gap-1">
                <Label htmlFor="email">Email address</Label>
                <Input
                  id="email"
                  type="email"
                  name="email"
                  required
                  autoFocus
                  tabIndex={1}
                  autoComplete="email"
                  placeholder="email@example.com"
                />
                <FieldError>{errors.email}</FieldError>
              </Field>

              <Field invalid={!!errors.password} className="gap-1">
                <div className="flex items-center">
                  <Label htmlFor="password">Password</Label>
                  <TextLink
                    href="/forgot-password"
                    className="ml-auto text-sm"
                    tabIndex={5}
                  >
                    Forgot your password?
                  </TextLink>
                </div>
                <PasswordInput
                  id="password"
                  name="password"
                  required
                  tabIndex={2}
                  autoComplete="current-password"
                  placeholder="Password"
                />
                <FieldError>{errors.password}</FieldError>
              </Field>

              <div className="flex items-center space-x-3">
                <Checkbox
                  id="remember"
                  name="remember"
                  value="true"
                  tabIndex={3}
                >
                  Remember me
                </Checkbox>
              </div>

              {(errors['']) && (
                <Field invalid>
                  <FieldError role="alert">{errors['']}</FieldError>
                </Field>
              )}
              <Button
                type="submit"
                className="mt-4 w-full"
                tabIndex={4}
                disabled={processing}
                data-test="login-button"
              >
                {processing && <Spinner />}
                Login
              </Button>
            </div>

            <div className="text-center text-sm text-muted-foreground">
              Don't have an account?{' '}
              <TextLink href="/register" tabIndex={5}>
                Register
              </TextLink>
            </div>
          </>
        )}
      </Form>

      {(status === 'password-reset' || status === 'email-confirmed') && (
        <div className="mb-4 text-center text-sm font-medium text-green-600">
          {status === 'password-reset' ? 'Your password was reset. Login with your new password.' : 'Your email is confirmed.'}
        </div>
      )}
      {status === 'two-factor-expired' && (
        <p role="status" className="text-center text-sm text-muted-foreground">
          Your two-factor sign-in has ended. Log in again to continue.
        </p>
      )}
    </>
  );
}

Login.layout = {
  title: 'Login to your account',
  description: 'Enter your email and password below to login',
};
