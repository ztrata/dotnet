import { Form, Head } from '@inertiajs/react';
import { PasswordInput } from '@/components/forms/password-input';
import { TextLink } from '@/components/text-link';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Spinner } from '@/components/ui/spinner';

export default function Register() {
  return (
    <>
      <Head title="Register" />
      <Form
        action="/register"
        method="post"
        resetOnSuccess={['password']}
        disableWhileProcessing
        className="flex flex-col gap-6"
      >
        {({ processing, errors }) => (
          <>
            <div className="grid gap-4">
              <Field invalid={!!errors.name} className="gap-1">
                <Label>Name</Label>
                <Input
                  type="text"
                  required
                  autoFocus
                  tabIndex={1}
                  autoComplete="name"
                  name="name"
                  placeholder="Full name"
                />
                <FieldError className="mt-2">{errors.name}</FieldError>
              </Field>

              <Field invalid={!!errors.email}>
                <Label>Email address</Label>
                <Input
                  type="email"
                  required
                  tabIndex={2}
                  autoComplete="email"
                  name="email"
                  placeholder="email@example.com"
                />
                <FieldError>{errors.email}</FieldError>
              </Field>

              <Field invalid={!!errors.password} className="gap-1">
                <Label>Password</Label>
                <PasswordInput
                  required
                  tabIndex={3}
                  autoComplete="new-password"
                  name="password"
                  placeholder="Password"
                />
                <FieldError role="alert">{errors.password}</FieldError>
              </Field>
              {(errors['']) && (
                <Field invalid>
                  <FieldError role="alert">{errors['']}</FieldError>
                </Field>
              )}
              <Button
                type="submit"
                className="mt-2 w-full"
                tabIndex={5}
                data-test="register-user-button"
              >
                {processing && <Spinner />}
                Create account
              </Button>
            </div>

            <div className="text-center text-sm text-muted-foreground">
              Already have an account?{' '}
              <TextLink href="/login" tabIndex={6}>
                Login
              </TextLink>
            </div>
          </>
        )}
      </Form>
    </>
  );
}

Register.layout = {
  title: 'Create an account',
  description: 'Enter your details below to create your account',
};
