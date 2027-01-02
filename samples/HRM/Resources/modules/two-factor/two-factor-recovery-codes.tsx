import { Form } from '@inertiajs/react';
import { KeyRound } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog';
import { FieldError } from '@/components/ui/field';
import { Item, ItemActions, ItemContent, ItemDescription, ItemMedia, ItemTitle } from '@/components/ui/item';
import { getTwoFactorData } from './use-two-factor-auth';

const recoveryCodesPath = '/settings/two-factor/recovery-codes';

export function TwoFactorRecoveryCodes() {
  const [open, setOpen] = useState(false);

  return (
    <Dialog open={open} onOpenChange={({ open }) => setOpen(open)}>
      <Item>
        <ItemMedia variant="icon">
          <KeyRound className="size-5" aria-hidden="true" />
        </ItemMedia>
        <ItemContent className="min-w-0">
          <ItemTitle>Recovery codes</ItemTitle>
          <ItemDescription className="line-clamp-none">
            Save these single-use codes somewhere safe.
          </ItemDescription>
        </ItemContent>
        <ItemActions className="@max-sm/panel:w-full @max-sm/panel:justify-end">
          <DialogTrigger render={<Button type="button" variant="outline" />}>
            View recovery codes
          </DialogTrigger>
        </ItemActions>
      </Item>

      <DialogContent>
        <DialogHeader className="pr-8">
          <DialogTitle>Recovery codes</DialogTitle>
          <DialogDescription>
            Save these single-use codes somewhere safe. Regenerating codes invalidates the previous set.
          </DialogDescription>
        </DialogHeader>
        {open && <RecoveryCodesForm />}
      </DialogContent>
    </Dialog>
  );
}

function RecoveryCodesForm() {
  const [codes, setCodes] = useState<string[] | null>();
  const [loadAttempt, setLoadAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    getTwoFactorData<string[]>(recoveryCodesPath, controller.signal)
      .then((codes) => {
        if (!controller.signal.aborted) setCodes(codes);
      })
      .catch(() => {
        if (!controller.signal.aborted) setCodes(null);
      });

    return () => controller.abort();
  }, [loadAttempt]);

  function reloadCodes() {
    setCodes(undefined);
    setLoadAttempt((attempt) => attempt + 1);
  }

  return (
    <Form
      action={recoveryCodesPath}
      method="post"
      options={{ preserveScroll: true }}
      onSuccess={reloadCodes}
      className="space-y-4"
    >
      {({ errors, processing }) => (
        <>
          {codes === null ? (
            <FieldError>Could not load your recovery codes.</FieldError>
          ) : processing || !codes ? (
            <p role="status">Loading recovery codes…</p>
          ) : codes.length ? (
            <ul className="grid gap-2 rounded-lg bg-muted p-4 font-mono text-sm sm:grid-cols-2">
              {codes.map((code) => <li key={code}>{code}</li>)}
            </ul>
          ) : (
            <p>You have used all your recovery codes.</p>
          )}
          <FieldError>{errors.twoFactor ?? errors['']}</FieldError>
          <DialogFooter showCloseButton>
            {codes === null ? (
              <Button type="button" variant="outline" onClick={reloadCodes}>Try again</Button>
            ) : (
              <Button type="submit" variant="outline" disabled={processing || !codes}>Regenerate codes</Button>
            )}
          </DialogFooter>
        </>
      )}
    </Form>
  );
}
