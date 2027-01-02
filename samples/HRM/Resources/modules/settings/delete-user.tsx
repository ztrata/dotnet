import { Form, router } from '@inertiajs/react';
import { CircleAlertIcon } from 'lucide-react';
import { useRef, useState } from 'react';
import { PasswordInput } from '@/components/forms/password-input';
import {
  Alert,
  AlertAction,
  AlertDescription,
  AlertTitle,
} from '@/components/ui/alert';
import { Button } from '@/components/ui/button';
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog';
import { Field, FieldError } from '@/components/ui/field';
import { Label } from '@/components/ui/label';

export function DeleteUser() {
  const passwordInput = useRef<HTMLInputElement>(null);
  const [open, setOpen] = useState(false);

  return (
    <div className="space-y-6">
      <Dialog open={open} onOpenChange={({ open }) => setOpen(open)}>
        <Alert variant="destructive">
          <CircleAlertIcon aria-hidden="true" />
          <AlertTitle>Delete account?</AlertTitle>
          <AlertDescription>You are about to permanently delete your account and its passkeys.</AlertDescription>
          <AlertAction>
            <DialogTrigger
              render={
                <Button
                  variant="outline"
                  size="sm"
                  data-test="delete-user-button"
                />
              }
            >
              Delete account
            </DialogTrigger>
          </AlertAction>
        </Alert>
        <DialogContent>
          <DialogTitle>
            Are you sure you want to delete your account?
          </DialogTitle>
          <DialogDescription>
            Enter your password to permanently delete your account and its passkeys.
          </DialogDescription>

          <Form
            action="/settings/general"
            method="delete"
            options={{
              preserveScroll: true,
            }}
            onError={() => passwordInput.current?.focus()}
            onSuccess={() => {
              setOpen(false);
              router.flushAll();
            }}
            resetOnError
            resetOnSuccess
            className="space-y-6"
          >
            {({ resetAndClearErrors, processing, errors }) => (
              <>
                <Field invalid={!!(errors.password ?? errors[''])}>
                  <Label
                    htmlFor="delete-account-password"
                    className="sr-only"
                  >
                    Password
                  </Label>

                  <PasswordInput
                    id="delete-account-password"
                    name="password"
                    ref={passwordInput}
                    placeholder="Password"
                    autoComplete="current-password"
                    required
                  />

                  <FieldError>{errors.password ?? errors['']}</FieldError>
                </Field>

                <DialogFooter className="gap-2">
                  <DialogClose
                    render={
                      <Button
                        type="button"
                        variant="secondary"
                        onClick={() =>
                          resetAndClearErrors()
                        }
                      />
                    }
                  >
                    Cancel
                  </DialogClose>

                  <Button
                    type="submit"
                    variant="destructive"
                    disabled={processing}
                    data-test="confirm-delete-user-button"
                  >
                    Delete account
                  </Button>
                </DialogFooter>
              </>
            )}
          </Form>
        </DialogContent>
      </Dialog>
    </div>
  );
}
