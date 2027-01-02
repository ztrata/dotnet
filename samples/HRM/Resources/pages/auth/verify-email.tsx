import { Form, Head } from '@inertiajs/react';
import { TextLink } from '@/components/text-link';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Spinner } from '@/components/ui/spinner';

type Props = {
  token: string | null;
  sent: boolean;
  canResend: boolean;
};

export default function VerifyEmail({ token, sent, canResend }: Props) {
  return (
    <>
      <Head title="Email verification" />

      {sent && (
        <p role="status" className="text-center text-sm text-muted-foreground">
          Check your inbox for a confirmation link.
        </p>
      )}

      {token && (
        <Form action="/confirm-email" method="post" transform={() => ({ token })}>
          {({ processing, errors }) => (
            <div className="space-y-3 text-center">
              {(errors.token ?? errors['']) && (
                <Field invalid>
                  <FieldError>{errors.token ?? errors['']}</FieldError>
                </Field>
              )}
              <Button disabled={processing} type="submit">
                {processing && <Spinner />}
                Confirm email
              </Button>
            </div>
          )}
        </Form>
      )}

      {canResend ? (
        <div className="space-y-4 text-center">
          <Form action="/resend-confirmation" method="post">
            {({ processing, errors }) => (
              <>
                {(errors.email ?? errors['']) && (
                  <Field invalid>
                    <FieldError>{errors.email ?? errors['']}</FieldError>
                  </Field>
                )}
                <Button disabled={processing} type="submit" variant="secondary">
                  {processing && <Spinner />}
                  Resend verification email
                </Button>
              </>
            )}
          </Form>
          <TextLink href="/logout" method="post" as="button">Log out</TextLink>
        </div>
      ) : !token && (
        <TextLink href="/login" className="text-center">Log in</TextLink>
      )}
    </>
  );
}

VerifyEmail.layout = {
  title: 'Email verification',
  description: 'Open the link in your email to confirm your address.',
};
