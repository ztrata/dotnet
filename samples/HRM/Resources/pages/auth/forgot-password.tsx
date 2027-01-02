import { Form, Head } from '@inertiajs/react';
import { LoaderCircle } from 'lucide-react';
import { TextLink } from '@/components/text-link';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';

export default function ForgotPassword({ sent }: { sent: boolean }) {
  return (
    <>
      <Head title="Forgot password" />

      {sent && (
        <div className="mb-4 text-center text-sm font-medium text-green-600">
          If an account matches that email, a reset link will arrive shortly.
        </div>
      )}

      <div className="space-y-6">
        <Form action="/forgot-password" method="post">
          {({ processing, errors }) => (
            <>
              <Field invalid={!!errors.email} className="gap-1">
                <Label htmlFor="email">Email address</Label>
                <Input
                  id="email"
                  type="email"
                  name="email"
                  autoComplete="off"
                  autoFocus
                  placeholder="email@example.com"
                />

                <FieldError>{errors.email}</FieldError>
              </Field>
              {(errors['']) && (
                <Field invalid>
                  <FieldError>{errors['']}</FieldError>
                </Field>
              )}

              <div className="my-6 flex items-center justify-start">
                <Button
                  className="w-full"
                  disabled={processing}
                  data-test="email-password-reset-link-button"
                >
                  {processing && (
                    <LoaderCircle className="h-4 w-4 animate-spin" />
                  )}
                  Email password reset link
                </Button>
              </div>
            </>
          )}
        </Form>

        <div className="space-x-1 text-center text-sm text-muted-foreground">
          <span>Or, return to</span>
          <TextLink href="/login">login</TextLink>
        </div>
      </div>
    </>
  );
}

ForgotPassword.layout = {
  title: 'Forgot password',
  description: 'Enter your email to receive a password reset link',
};
