import { KeyRound } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Field, FieldError } from '@/components/ui/field';
import { Separator } from '@/components/ui/separator';
import { Spinner } from '@/components/ui/spinner';
import { usePasskeyVerify } from './use-passkeys';

type Props = {
  action?: string;
  data?: object;
  label?: string;
  loadingLabel?: string;
  separator?: string;
};

export function PasskeyVerify({
  action = '/passkeys/login',
  data,
  label,
  loadingLabel,
  separator,
}: Props = {}) {
  const { start, isLoading, error, isSupported } = usePasskeyVerify(action, data);

  if (!isSupported) {
    return null;
  }

  return (
    <>
      <div className="grid gap-2">
        <Button
          type="button"
          variant="outline"
          className="w-full"
          onClick={start}
          disabled={isLoading}
        >
          {isLoading ? <Spinner /> : <KeyRound className="h-4 w-4" />}
          {isLoading
            ? (loadingLabel ?? 'Authenticating...')
            : (label ?? 'Sign in with a passkey')}
        </Button>
        {error && (
          <Field invalid>
            <FieldError className="text-center">{error}</FieldError>
          </Field>
        )}
      </div>

      <div className="relative my-2">
        <div className="absolute inset-0 flex items-center">
          <Separator className="w-full" />
        </div>
        <div className="relative flex justify-center text-xs uppercase">
          <span className="bg-background px-2 text-muted-foreground">
            {separator ?? 'Or continue with email'}
          </span>
        </div>
      </div>
    </>
  );
}
