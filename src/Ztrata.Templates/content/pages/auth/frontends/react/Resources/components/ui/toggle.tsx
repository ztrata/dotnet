"use client";

import { Toggle as TogglePrimitive } from "@wirekyt/react/toggle";
import { cva } from "class-variance-authority";
import type { VariantProps } from "class-variance-authority";
import { cn } from "cn";
import type * as React from "react";

const toggleVariants = cva("inline-flex items-center justify-center rounded-lg text-sm font-medium whitespace-nowrap transition-colors outline-none hover:bg-fill-subtle hover:text-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/30 disabled:pointer-events-none disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-destructive/20 aria-pressed:bg-fill-default data-[state=on]:bg-fill-default data-pressed:bg-fill-default dark:aria-invalid:ring-destructive/40 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4 group/toggle", {
  defaultVariants: {
    size: "default",
    variant: "default",
  },
  variants: {
    size: {
      default: "h-8 min-w-8 gap-1.5 px-3",
      lg: "h-9 min-w-9 gap-1.5 px-3.5",
      sm: "h-7 min-w-7 gap-1 rounded-md px-2.5",
    },
    variant: {
      default: "bg-transparent",
      outline: "border border-border bg-transparent [&.h-8]:px-2.75 [&.h-7]:px-2.25 [&.h-9]:px-3.25",
    },
  },
});

const Toggle = ({
  className,
  variant = "default",
  size = "default",
  ...props
}: React.ComponentProps<typeof TogglePrimitive.Root> & VariantProps<typeof toggleVariants>) => (
  <TogglePrimitive.Root
    data-slot="toggle"
    className={cn(toggleVariants({ className, size, variant }))}
    {...props}
  />
);

const ToggleIndicator = ({
  className,
  ...props
}: React.ComponentProps<typeof TogglePrimitive.Indicator>) => (
  <TogglePrimitive.Indicator
    data-slot="toggle-indicator"
    className={cn("", className)}
    {...props}
  />
);

const ToggleContext = TogglePrimitive.Context;

export { Toggle, toggleVariants, ToggleContext, ToggleIndicator };
export { useToggle, useToggleContext } from "@wirekyt/react/toggle";
