import { useId } from 'react';
import { Field, FieldError } from '@/components/ui/field';
import { InputOTP, InputOTPGroup, InputOTPLabel, InputOTPSlot } from '@/components/ui/input-otp';

export const codeLength = 6;

export function isCompleteCode(code: string[]) {
  return /^[0-9]{6}$/.test(code.join(''));
}

export function AuthenticationCodeInput({ value, onChange, error, disabled }: {
  value: string[];
  onChange: (value: string[]) => void;
  error?: string;
  disabled: boolean;
}) {
  const errorId = useId();

  return (
    <Field invalid={!!error} className="items-center gap-3 text-center">
      <InputOTP
        count={codeLength}
        value={value}
        onValueChange={({ value }) => onChange(value)}
        disabled={disabled}
        invalid={!!error}
        otp
        autoFocus
      >
        <InputOTPLabel className="sr-only">Authentication code</InputOTPLabel>
        <InputOTPGroup>
          {Array.from({ length: codeLength }, (_, index) => (
            <InputOTPSlot key={index} index={index} aria-describedby={error ? errorId : undefined} />
          ))}
        </InputOTPGroup>
      </InputOTP>
      <FieldError id={errorId}>{error}</FieldError>
    </Field>
  );
}
