import { useState } from 'react';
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
import { usePasskeyRegister } from './use-passkeys';

type Props = {
  onSuccess: () => void;
};

function getSuggestedName() {
  const ua = navigator.userAgent;

  const browser = [
    { pattern: /Edg|Edge/, name: 'Edge' },
    { pattern: /OPR|Opera|OPiOS/, name: 'Opera' },
    { pattern: /Firefox|FxiOS/, name: 'Firefox' },
    { pattern: /Chrome|CriOS/, name: 'Chrome' },
    { pattern: /Safari/, name: 'Safari' },
  ].find(({ pattern }) => pattern.test(ua))?.name;

  const os = [
    { pattern: /iPhone/, name: 'iPhone' },
    { pattern: /iPad|Macintosh(?=.*Mobile)/, name: 'iPad' },
    { pattern: /Android/, name: 'Android' },
    { pattern: /Mac/, name: 'Mac' },
    { pattern: /Windows/, name: 'Windows' },
  ].find(({ pattern }) => pattern.test(ua))?.name;

  return [browser, os].filter(Boolean).join(' on ') || '';
}

export function PasskeyRegistration({ onSuccess }: Props) {
  const [name, setName] = useState('');
  const [open, setOpen] = useState(false);
  const { start, isLoading, error, isSupported, clearError } = usePasskeyRegister(name, () => {
    setOpen(false);
    onSuccess();
  });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (isLoading || !name.trim()) {
      return;
    }

    await start();
  };

  const handleOpenChange = ({ open }: { open: boolean }) => {
    if (isLoading) return;

    if (open) {
      setName(getSuggestedName());
      clearError();
    }
    setOpen(open);
  };

  if (!isSupported) {
    return (
      <div className="text-sm text-muted-foreground">
        Passkeys are not supported in this browser.
      </div>
    );
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogTrigger render={<Button type="button" variant="outline" />}>
        Add passkey
      </DialogTrigger>
      <DialogContent showCloseButton={!isLoading}>
        <DialogHeader>
          <DialogTitle>Add passkey</DialogTitle>
          <DialogDescription>Give this passkey a name so you can identify it later.</DialogDescription>
        </DialogHeader>
        <form onSubmit={handleSubmit} className="space-y-4">
          <Field invalid={!!error}>
            <Label htmlFor="passkey-name">Passkey name</Label>
            <Input
              id="passkey-name"
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              maxLength={100}
              placeholder="e.g., MacBook Pro, iPhone"
              readOnly={isLoading}
              autoFocus
            />
            <FieldError>{error}</FieldError>
          </Field>
          <DialogFooter>
            <DialogClose render={<Button type="button" variant="outline" disabled={isLoading} />}>
              Cancel
            </DialogClose>
            <Button type="submit" disabled={isLoading || !name.trim()}>
              {isLoading ? 'Registering...' : 'Register'}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
