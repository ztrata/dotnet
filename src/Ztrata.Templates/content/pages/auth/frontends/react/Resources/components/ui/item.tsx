import { wire } from "@wirekyt/react";
import { cva, type VariantProps } from "class-variance-authority";
import { cn } from "cn";
import * as React from "react";

import { Separator } from "@/components/ui/separator";

function ItemGroup({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div
      role="list"
      data-slot="item-group"
      className={cn("flex w-full flex-col gap-4 has-data-[size=sm]:gap-2.5 has-data-[size=xs]:gap-2", className)}
      {...props}
    />
  );
}

function ItemSeparator({ className, ...props }: React.ComponentProps<typeof Separator>) {
  return (
    <Separator
      data-slot="item-separator"
      orientation="horizontal"
      className={cn("mt-2 mb-[7px] shrink-0 bg-border data-[orientation=horizontal]:h-px data-[orientation=horizontal]:w-full data-[orientation=vertical]:w-px data-[orientation=vertical]:self-stretch", className)}
      {...props}
    />
  );
}

const itemVariants = cva("flex w-full flex-wrap items-center rounded-2xl border text-sm transition-colors duration-100 outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/30 [a]:hover:bg-fill-subtle [&:is([data-variant='default'],_[data-variant='muted'])[data-size='default']]:px-3.75 [&:is([data-variant='default'],_[data-variant='muted'])[data-size='default']]:py-3.25 [&:is([data-variant='default'],_[data-variant='muted'])[data-size='sm']]:px-3.25 [&:is([data-variant='default'],_[data-variant='muted'])[data-size='sm']]:py-2.75 [&:is([data-variant='default'],_[data-variant='muted'])[data-size='xs']]:px-2.75 [&:is([data-variant='default'],_[data-variant='muted'])[data-size='xs']]:py-1.75", {
  variants: {
    variant: {
      default: "border-transparent",
      outline: "border-border",
      muted: "border-transparent bg-fill-subtle [a]:hover:bg-fill-default",
    },
    size: {
      default: "gap-3.5 px-4 py-3.5",
      sm: "gap-3.5 px-3.5 py-3",
      xs: "gap-2 px-3 py-2 in-data-[slot=dropdown-menu-content]:p-0",
    },
  },
  defaultVariants: {
    variant: "default",
    size: "default",
  },
});

function Item({
  className,
  variant = "default",
  size = "default",
  ...props
}: React.ComponentProps<typeof wire.div> & VariantProps<typeof itemVariants>) {
  return (
    <wire.div
      data-slot="item"
      data-variant={variant}
      data-size={size}
      className={cn(itemVariants({ variant, size, className }))}
      {...props}
    />
  );
}

const itemMediaVariants = cva("flex shrink-0 items-center justify-center gap-2 [&_svg]:pointer-events-none [[data-slot='item']:has([data-slot='item-description'])_&]:translate-y-0.5 [[data-slot='item']:has([data-slot='item-description'])_&]:self-start", {
  variants: {
    variant: {
      default: "bg-transparent",
      icon: "[&_svg:not([class*='size-'])]:size-4",
      image: "size-10 overflow-hidden rounded-lg bg-fill-default text-muted-foreground [&_img]:size-full [&_img]:object-cover [&_svg:not([class*='size-'])]:size-4",
    },
  },
  defaultVariants: {
    variant: "default",
  },
});

function ItemMedia({
  className,
  variant = "default",
  ...props
}: React.ComponentProps<typeof wire.div> & VariantProps<typeof itemMediaVariants>) {
  return (
    <wire.div
      data-slot="item-media"
      data-variant={variant}
      className={cn(itemMediaVariants({ variant, className }))}
      {...props}
    />
  );
}

function ItemContent({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="item-content" className={cn("flex flex-1 flex-col gap-1 [&+[data-slot=item-content]]:flex-none", className)} {...props} />
  );
}

function ItemTitle({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return <wire.div data-slot="item-title" className={cn("line-clamp-1 flex w-fit items-center gap-2 text-sm font-medium underline-offset-4", className)} {...props} />;
}

function ItemDescription({ className, ...props }: React.ComponentProps<typeof wire.p>) {
  return (
    <wire.p
      data-slot="item-description"
      className={cn("line-clamp-2 text-start text-sm font-normal text-muted-foreground [&>a]:underline [&>a]:underline-offset-4 [&>a:hover]:text-primary", className)}
      {...props}
    />
  );
}

function ItemActions({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="item-actions" className={cn("flex items-center gap-2", className)} {...props} />
  );
}

function ItemHeader({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="item-header" className={cn("flex basis-full items-center justify-between gap-2", className)} {...props} />
  );
}

function ItemFooter({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="item-footer" className={cn("flex basis-full items-center justify-between gap-2", className)} {...props} />
  );
}

export {
  Item,
  ItemMedia,
  ItemContent,
  ItemActions,
  ItemGroup,
  ItemSeparator,
  ItemTitle,
  ItemDescription,
  ItemHeader,
  ItemFooter,
};
