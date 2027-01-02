import { Form, Head } from '@inertiajs/react';
import { useRef } from 'react';
import { PasswordInput } from '@/components/forms/password-input';
import {
  Panel,
  PanelBody,
  PanelDescription,
  PanelFooter,
  PanelHeader,
  PanelRow,
  PanelTitle,
} from '@/components/panel';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Label } from '@/components/ui/label';
import { ManagePasskeys, type ManagePasskeysProps } from '@/modules/passkeys/manage-passkeys';
import { ManageTwoFactor } from '@/modules/two-factor/manage-two-factor';

type Props = ManagePasskeysProps & {
  status?: string;
  twoFactorEnabled: boolean;
};

const messages = new Map([
  ['password-changed', 'Your password was changed.'],
  ['passkey-removed', 'The passkey was removed.'],
]);

export default function Security({ passkeys, status, twoFactorEnabled }: Props) {
  const message = status && messages.get(status);
  const passwordInput = useRef<HTMLInputElement>(null);
  const currentPasswordInput = useRef<HTMLInputElement>(null);

  return (
    <div className="space-y-4">
      <Head title="Security settings" />

      {message && (
        <p role="status" className="rounded-lg border border-border bg-muted/35 px-4 py-3 text-sm">
          {message}
        </p>
      )}

      <Panel aria-labelledby="security-password">
        <PanelHeader>
          <PanelTitle id="security-password">Update password</PanelTitle>
          <PanelDescription>Use a long, unique password to secure your account.</PanelDescription>
        </PanelHeader>

        <Form
          action="/settings/password"
          method="put"
          options={{ preserveScroll: true }}
          resetOnError
          resetOnSuccess
          onError={(errors) => {
            if (errors.newPassword) {
              passwordInput.current?.focus();
            }

            if (errors.currentPassword) {
              currentPasswordInput.current?.focus();
            }
          }}
        >
          {({ errors, isDirty, processing, resetAndClearErrors }) => (
            <>
              <PanelBody>
                <PanelRow>
                  <Label htmlFor="currentPassword">Current password</Label>
                  <Field invalid={!!errors.currentPassword}>
                    <PasswordInput
                      id="currentPassword"
                      ref={currentPasswordInput}
                      name="currentPassword"
                      autoComplete="current-password"
                      aria-describedby={errors.currentPassword ? 'current-password-error' : undefined}
                      required
                    />
                    <FieldError id="current-password-error">{errors.currentPassword}</FieldError>
                  </Field>
                </PanelRow>

                <PanelRow>
                  <Label htmlFor="newPassword">New password</Label>
                  <Field invalid={!!(errors.newPassword ?? errors[''])}>
                    <PasswordInput
                      id="newPassword"
                      ref={passwordInput}
                      name="newPassword"
                      autoComplete="new-password"
                      aria-describedby={errors.newPassword || errors[''] ? 'new-password-error' : undefined}
                      minLength={8}
                      required
                    />
                    <FieldError id="new-password-error">{errors.newPassword ?? errors['']}</FieldError>
                  </Field>
                </PanelRow>
              </PanelBody>

              <PanelFooter>
                <Button
                  type="button"
                  variant="outline"
                  disabled={processing || (!isDirty && Object.keys(errors).length === 0)}
                  onClick={() => resetAndClearErrors()}
                >
                  Cancel
                </Button>
                <Button type="submit" disabled={processing || !isDirty} data-test="update-password-button">
                  Save changes
                </Button>
              </PanelFooter>
            </>
          )}
        </Form>
      </Panel>

      <ManageTwoFactor enabled={twoFactorEnabled} />
      <ManagePasskeys passkeys={passkeys} />
    </div>
  );
}
