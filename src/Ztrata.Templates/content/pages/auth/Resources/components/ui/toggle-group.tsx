"use client";

import { createContext } from "@wirekyt/react";
import { ToggleGroup as ToggleGroupPrimitive } from "@wirekyt/react/toggle-group";
import type { VariantProps } from "class-variance-authority";
import { cn } from "cn";
import * as React from "react";

import { toggleVariants } from "@/components/ui/toggle";

const [ToggleGroupProvider, useToggleGroupStyleContext] = createContext<
  VariantProps<typeof toggleVariants> & {
    spacing?: number;
    orientation?: "horizontal" | "vertical";
  }
>({
  name: "ToggleGroupContext",
  defaultValue: {
    orientation: "horizontal",
    size: "default",
    spacing: 2,
    variant: "default",
  },
});

const ToggleGroup = ({
  className,
  variant,
  size,
  spacing = 2,
  orientation = "horizontal",
  children,
  ...props
}: React.ComponentProps<typeof ToggleGroupPrimitive.Root> &
  VariantProps<typeof toggleVariants> & {
    spacing?: number;
    orientation?: "horizontal" | "vertical";
  }) => {
  const contextValue = React.useMemo(
    () => ({ orientation, size, spacing, variant }),
    [orientation, size, spacing, variant],
  );

  return (
    <ToggleGroupPrimitive.Root
      data-slot="toggle-group"
      data-variant={variant}
      data-size={size}
      data-spacing={spacing}
      data-orientation={orientation}
      orientation={orientation}
      style={{ "--gap": spacing } as React.CSSProperties}
      className={cn("flex w-fit flex-row items-center gap-[--spacing(var(--gap))] data-[spacing=0]:data-[variant=outline]:data-horizontal:rounded-full data-vertical:flex-col data-vertical:items-stretch data-[spacing=0]:data-[variant=outline]:data-vertical:rounded-2xl group/toggle-group", className)}
      {...props}
    >
      <ToggleGroupProvider value={contextValue}>{children}</ToggleGroupProvider>
    </ToggleGroupPrimitive.Root>
  );
};

const ToggleGroupItem = ({
  className,
  children,
  variant = "default",
  size = "default",
  ...props
}: React.ComponentProps<typeof ToggleGroupPrimitive.Item> &
  VariantProps<typeof toggleVariants>) => {
  const context = useToggleGroupStyleContext();

  return (
    <ToggleGroupPrimitive.Item
      data-slot="toggle-group-item"
      data-variant={context.variant || variant}
      data-size={context.size || size}
      data-spacing={context.spacing}
      className={cn(
        "shrink-0 group-data-[spacing=0]/toggle-group:rounded-none group-data-[spacing=0]/toggle-group:shadow-none focus:z-10 focus-visible:z-10 group-data-horizontal/toggle-group:data-[spacing=0]:first:rounded-l-full group-data-vertical/toggle-group:data-[spacing=0]:first:rounded-t-2xl group-data-horizontal/toggle-group:data-[spacing=0]:last:rounded-r-full group-data-vertical/toggle-group:data-[spacing=0]:last:rounded-b-2xl group-data-horizontal/toggle-group:data-[spacing=0]:data-[variant=outline]:not-last:border-r-transparent group-data-vertical/toggle-group:data-[spacing=0]:data-[variant=outline]:not-last:border-b-transparent",
        toggleVariants({
          size: context.size || size,
          variant: context.variant || variant,
        }),
        className,
      )}
      {...props}
    >
      {children}
    </ToggleGroupPrimitive.Item>
  );
};

const ToggleGroupContext = ToggleGroupPrimitive.Context;
const ToggleGroupRootProvider = ToggleGroupPrimitive.RootProvider;

export { ToggleGroup, ToggleGroupItem, ToggleGroupContext, ToggleGroupRootProvider };
export {
  useToggleGroup,
  useToggleGroupContext,
  type ToggleGroupValueChangeDetails,
} from "@wirekyt/react/toggle-group";
