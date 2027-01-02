import { Form, Head } from '@inertiajs/react';
import { useState } from 'react';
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
import { TextLink } from '@/components/text-link';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog';
import { Field, FieldError } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { useInitials } from '@/hooks/use-initials';
import { AppearanceTabs } from '@/modules/settings/appearance-tabs';
import { DeleteUser } from '@/modules/settings/delete-user';

type Props = {
  name: string;
  email: string;
  emailConfirmed: boolean;
  status?: string;
};

const messages = new Map([
  ['details-updated', 'Your details were updated.'],
  ['details-error', 'Your details could not be saved. Review your details and try again.'],
  ['email-confirmed', 'Your email is confirmed.'],
  ['email-change-sent', 'Check your new inbox to confirm the change.'],
  ['account-delete-error', 'Your account could not be deleted. Please try again.'],
]);

export default function General({ name, email, emailConfirmed, status }: Props) {
  const message = status && messages.get(status);
  const [changingEmail, setChangingEmail] = useState(false);
  const getInitials = useInitials();

  return (
    <div className="space-y-4">
      <Head title="Settings" />
      {message && (
        <p
          role={status?.endsWith('-error') ? 'alert' : 'status'}
          className="rounded-lg border border-border bg-muted/35 px-4 py-3 text-sm"
        >
          {message}
        </p>
      )}

      <Dialog open={changingEmail} onOpenChange={({ open }) => setChangingEmail(open)}>
        <Panel>
          <PanelHeader>
            <PanelTitle id="profile-details">Details</PanelTitle>
            <PanelDescription>Personal account information.</PanelDescription>
          </PanelHeader>

          <Form key={name} action="/settings/general" method="put" options={{ preserveScroll: true }}>
            {({ processing, errors, isDirty, resetAndClearErrors }) => (
              <>
                <PanelBody>
                  <PanelRow>
                    <div className="space-y-1">
                      <Label htmlFor="name">Full name</Label>
                      <p id="name-description" className="text-sm text-muted-foreground">Displayed on your account.</p>
                    </div>
                    <Field invalid={!!(errors.name ?? errors[''])}>
                      <Input
                        id="name"
                        name="name"
                        defaultValue={name}
                        autoComplete="name"
                        aria-describedby={(errors.name ?? errors['']) ? 'name-description name-error' : 'name-description'}
                        required
                        maxLength={100}
                      />
                      <FieldError>{errors.name ?? errors['']}</FieldError>
                    </Field>
                  </PanelRow>

                  <PanelRow>
                    <div>
                      <div className="flex flex-wrap items-center gap-2">
                        <p className="text-sm font-medium">Email address</p>
                        {emailConfirmed && (
                          <Badge variant="secondary" className="bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300">
                            Verified
                          </Badge>
                        )}
                      </div>
                      <p className="text-sm text-muted-foreground">Primary sign-in email.</p>
                    </div>
                    <div className="space-y-2">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="min-w-0 flex-1 rounded-lg border border-border px-2.5 py-1.5 text-sm break-all">{email}</span>
                        <DialogTrigger aria-label="Change email address" render={<Button variant="outline" type="button" />}>
                          Change
                        </DialogTrigger>
                      </div>
                      {!emailConfirmed && <TextLink href="/confirm-email">Confirm your email address</TextLink>}
                    </div>
                  </PanelRow>
                </PanelBody>

                <PanelFooter>
                  <Button type="button" variant="outline" disabled={processing || !isDirty} onClick={() => resetAndClearErrors()}>
                    Cancel
                  </Button>
                  <Button type="submit" disabled={processing || !isDirty}>
                    Save changes
                  </Button>
                </PanelFooter>
              </>
            )}
          </Form>
        </Panel>

        <DialogContent>
          <DialogHeader>
            <DialogTitle>Change email address</DialogTitle>
            <DialogDescription>Confirm the change from your new inbox.</DialogDescription>
          </DialogHeader>
          <Form
            action="/settings/email"
            method="put"
            options={{ preserveScroll: true }}
            resetOnError={['currentPassword']}
            onSuccess={() => setChangingEmail(false)}
            className="space-y-4"
          >
            {({ processing, errors }) => (
              <>
                <Field invalid={!!errors.email}>
                  <Label htmlFor="new-email">New email address</Label>
                  <Input
                    id="new-email"
                    name="email"
                    type="email"
                    autoComplete="email"
                    required
                    maxLength={256}
                  />
                  <FieldError>{errors.email}</FieldError>
                </Field>
                <Field invalid={!!(errors.currentPassword ?? errors[''])}>
                  <Label htmlFor="email-password">Current password</Label>
                  <PasswordInput
                    id="email-password"
                    name="currentPassword"
                    autoComplete="current-password"
                    required
                  />
                  <FieldError>{errors.currentPassword ?? errors['']}</FieldError>
                </Field>
                <DialogFooter>
                  <DialogClose render={<Button type="button" variant="outline" />}>Cancel</DialogClose>
                  <Button type="submit" disabled={processing}>Change email</Button>
                </DialogFooter>
              </>
            )}
          </Form>
        </DialogContent>
      </Dialog>

      <Panel aria-labelledby="profile-preferences">
        <PanelHeader>
          <PanelTitle id="profile-preferences">Preferences</PanelTitle>
        </PanelHeader>
        <PanelBody>
          <PanelRow>
            <div>
              <p className="text-sm font-medium">Appearance</p>
              <p className="text-sm text-muted-foreground">Set the theme for this browser.</p>
            </div>
            <AppearanceTabs className="w-full *:flex-1" />
          </PanelRow>
        </PanelBody>
      </Panel>

      <DeleteUser />
    </div>
  );
}
