import { Form } from '@inertiajs/react';
import { useEffect, useId, useState } from 'react';
import { renderSVG } from 'uqr';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Field, FieldError } from '@/components/ui/field';
import { InputOTP, InputOTPGroup, InputOTPSlot } from '@/components/ui/input-otp';
import { Spinner } from '@/components/ui/spinner';
import { useClipboard } from '@/hooks/use-clipboard';
import { codeLength, isCompleteCode } from './authentication-code-input';
import { getTwoFactorData } from './use-two-factor-auth';

type Setup = { key: string; uri: string };

export function TwoFactorSetupModal({ onClose }: { onClose: () => void }) {
  const [setup, setSetup] = useState<Setup>();
  const [loadError, setLoadError] = useState(false);
  const [code, setCode] = useState<string[]>([]);
  const [copiedText, copy] = useClipboard();
  const codeErrorId = useId();

  useEffect(() => {
    const controller = new AbortController();
    getTwoFactorData<Setup>('/settings/two-factor/setup', controller.signal)
      .then(setSetup)
      .catch(() => {
        if (!controller.signal.aborted) setLoadError(true);
      });

    return () => controller.abort();
  }, []);

  return (
    <Dialog open onOpenChange={({ open }) => { if (!open) onClose(); }}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Set up two-factor authentication</DialogTitle>
          <DialogDescription>
            Scan the QR code or enter the setup key in your authenticator app, then enter the six-digit code it generates.
          </DialogDescription>
        </DialogHeader>
        {loadError ? (
          <FieldError>Could not load the setup key. Close this dialog and try again.</FieldError>
        ) : setup ? (
          <div className="space-y-4">
            <img
              className="mx-auto size-48 rounded-md bg-white"
              alt="Authenticator setup QR code"
              src={`data:image/svg+xml,${encodeURIComponent(renderSVG(setup.uri, { border: 4 }))}`}
            />
            <div className="flex items-center gap-2 rounded-md bg-muted p-2">
              <code className="min-w-0 flex-1 break-all p-1 text-center text-sm">{setup.key}</code>
              <Button type="button" size="sm" variant="outline" onClick={() => void copy(setup.key)}>
                {copiedText === setup.key ? 'Copied' : 'Copy key'}
              </Button>
            </div>
            <Form
              action="/settings/two-factor/confirm"
              method="post"
              transform={() => ({ code: code.join('') })}
              options={{ preserveScroll: true }}
              onSuccess={onClose}
              onError={() => setCode([])}
              className="space-y-3"
            >
              {({ errors, processing }) => (
                <>
                  <Field invalid={!!errors.code}>
                    <InputOTP
                      count={codeLength}
                      value={code}
                      onValueChange={(details) => setCode(details.value)}
                      className="[&>[data-slot=input-otp-control]]:w-full"
                      aria-label="Verification code"
                      disabled={processing}
                      invalid={!!errors.code}
                      otp
                      autoFocus
                    >
                      {Array.from({ length: codeLength }, (_, index) => (
                        <InputOTPGroup key={index} className="flex-1">
                          <InputOTPSlot
                            index={index}
                            className="h-12 w-full"
                            aria-describedby={errors.code ? codeErrorId : undefined}
                          />
                        </InputOTPGroup>
                      ))}
                    </InputOTP>
                    <FieldError id={codeErrorId}>{errors.code}</FieldError>
                  </Field>
                  <FieldError>{errors.twoFactor ?? errors['']}</FieldError>
                  <Button type="submit" className="w-full" disabled={processing || !isCompleteCode(code)}>
                    Confirm
                  </Button>
                </>
              )}
            </Form>
          </div>
        ) : (
          <Spinner aria-label="Loading setup key" className="mx-auto" />
        )}
      </DialogContent>
    </Dialog>
  );
}
