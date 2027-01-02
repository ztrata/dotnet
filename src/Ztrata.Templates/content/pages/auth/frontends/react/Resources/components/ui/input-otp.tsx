"use client";

import { wire } from "@wirekyt/react";
import { useFieldContext } from "@wirekyt/react/field";
import { PinInput } from "@wirekyt/react/pin-input";
import { cn } from "cn";
import { MinusIcon } from "lucide-react";
import type { ComponentProps } from "react";

const InputOTP = ({ className, children, ref, ...props }: ComponentProps<typeof PinInput.Root>) => {
  const field = useFieldContext();

  return (
    <PinInput.Root
      ref={ref}
      field={field}
      data-slot="input-otp"
      className={cn("disabled:cursor-not-allowed", className)}
      {...props}
    >
      <PinInput.Control data-slot="input-otp-control" className="flex items-center gap-2 has-disabled:opacity-50">
        {children}
      </PinInput.Control>
      <PinInput.HiddenInput />
    </PinInput.Root>
  );
};

const InputOTPGroup = ({ className, ref, ...props }: ComponentProps<typeof wire.div>) => (
  <wire.div
    ref={ref}
    data-slot="input-otp-group"
    className={cn("flex items-center rounded-lg outline-1 -outline-offset-1 outline-field-border outline-solid has-aria-invalid:ring-2 has-aria-invalid:ring-destructive/20 has-aria-invalid:outline-destructive dark:has-aria-invalid:ring-destructive/40 dark:has-aria-invalid:outline-destructive/50", className)}
    {...props}
  />
);

const InputOTPSlot = ({ className, ref, ...props }: ComponentProps<typeof PinInput.Input>) => (
  <PinInput.Input
    ref={ref}
    data-slot="input-otp-slot"
    className={cn("relative flex size-8 items-center justify-center border-field-border bg-field text-center text-xs outline-1 -outline-offset-1 outline-transparent transition-[color,box-shadow,outline-color] duration-200 outline-solid first:rounded-l-lg last:rounded-r-lg data-[active=true]:z-10 data-[active=true]:ring-2 data-[active=true]:ring-ring/30 data-[active=true]:outline-ring data-[active=true]:aria-invalid:ring-destructive/20 data-[active=true]:aria-invalid:outline-destructive dark:data-[active=true]:aria-invalid:ring-destructive/40 dark:data-[active=true]:aria-invalid:outline-destructive/50 [&:not(:last-child)]:border-r", className)}
    {...props}
  />
);

const InputOTPSeparator = ({ ref, ...props }: ComponentProps<typeof wire.div>) => (
  <wire.div
    ref={ref}
    data-slot="input-otp-separator"
    className="flex items-center [&_svg:not([class*='size-'])]:size-4"
    role="separator"
    {...props}
  >
    <MinusIcon />
  </wire.div>
);

const InputOTPLabel = ({ className, ref, ...props }: ComponentProps<typeof PinInput.Label>) => (
  <PinInput.Label
    ref={ref}
    data-slot="input-otp-label"
    className={cn("", className)}
    {...props}
  />
);

const InputOTPContext = PinInput.Context;
const InputOTPRootProvider = PinInput.RootProvider;

export {
  InputOTP,
  InputOTPGroup,
  InputOTPSlot,
  InputOTPSeparator,
  InputOTPLabel,
  InputOTPContext,
  InputOTPRootProvider,
};

export {
  usePinInput,
  usePinInputContext,
  type PinInputValueChangeDetails,
} from "@wirekyt/react/pin-input";
