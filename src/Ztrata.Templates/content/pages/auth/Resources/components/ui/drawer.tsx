"use client";

import { Portal, wire } from "@wirekyt/react";
import {
  Drawer as DrawerPrimitive,
  useDrawer,
  useDrawerContext,
  type DrawerOpenChangeDetails,
} from "@wirekyt/react/drawer";
import { cn } from "cn";
import * as React from "react";

function Drawer({ ...props }: React.ComponentProps<typeof DrawerPrimitive.Root>) {
  return <DrawerPrimitive.Root data-slot="drawer" {...props} />;
}

function DrawerTrigger({ ...props }: React.ComponentProps<typeof DrawerPrimitive.Trigger>) {
  return <DrawerPrimitive.Trigger data-slot="drawer-trigger" {...props} />;
}

function DrawerClose({ ...props }: React.ComponentProps<typeof DrawerPrimitive.CloseTrigger>) {
  return <DrawerPrimitive.CloseTrigger data-slot="drawer-close" {...props} />;
}

function DrawerOverlay({
  className,
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Backdrop>) {
  return (
    <DrawerPrimitive.Backdrop
      data-slot="drawer-overlay"
      className={cn("fixed inset-0 z-50 min-h-dvh bg-black/30 opacity-[max(var(--drawer-overlay-min-opacity,0),calc(1-var(--drawer-swipe-progress)))] transition-opacity duration-450 ease-[cubic-bezier(0.32,0.72,0,1)] select-none data-[state=open]:animate-in data-[state=open]:fade-in-0 data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-ending-style:pointer-events-none data-ending-style:opacity-0 data-ending-style:duration-[calc(var(--drawer-swipe-strength)*400ms)] data-snap-points:[--drawer-overlay-min-opacity:0.5] data-starting-style:opacity-0 data-swiping:duration-0 supports-backdrop-filter:backdrop-blur-sm supports-[-webkit-touch-callout:none]:absolute", className)}
      {...props}
    />
  );
}

function DrawerContent({
  className,
  children,
  showHandle = true,
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Content> & {
  showHandle?: boolean;
}) {
  return (
    <Portal>
      <DrawerOverlay />
      <DrawerPrimitive.Positioner className="fixed inset-0 z-50 flex items-stretch overscroll-y-none data-[swipe-direction=down]:flex-col data-[swipe-direction=down]:justify-end data-[swipe-direction=up]:flex-col data-[swipe-direction=up]:justify-start data-[swipe-direction=left]:flex-row data-[swipe-direction=left]:justify-start data-[swipe-direction=right]:flex-row data-[swipe-direction=right]:justify-end">
        <DrawerPrimitive.Content
          data-slot="drawer-content"
          className={cn("pointer-events-auto relative z-50 m-(--drawer-inset,0px) flex h-auto max-h-[100dvh] min-h-0 w-auto flex-col rounded-4xl bg-popover text-sm text-popover-foreground shadow-(--shadow-dialog) ring-1 ring-border transition-[transform,height,opacity,filter] duration-450 ease-[cubic-bezier(0.22,1,0.36,1)] will-change-transform outline-none select-none [--bleed:3rem] [--drawer-bleed-background:transparent] [--drawer-inset:--spacing(2)] data-[state=closed]:animate-out data-[state=open]:animate-in data-[state=closed]:data-[swipe-direction=down]:slide-out-to-bottom data-[state=open]:data-[swipe-direction=down]:slide-in-from-bottom data-[state=closed]:data-[swipe-direction=up]:slide-out-to-top data-[state=open]:data-[swipe-direction=up]:slide-in-from-top data-[state=closed]:data-[swipe-direction=left]:slide-out-to-left data-[state=open]:data-[swipe-direction=left]:slide-in-from-left data-[state=closed]:data-[swipe-direction=right]:slide-out-to-right data-[state=open]:data-[swipe-direction=right]:slide-in-from-right data-[swiping]:animate-none data-nested-drawer-open:overflow-hidden data-nested-drawer-open:brightness-95 after:pointer-events-none after:absolute after:bg-(--drawer-bleed-background,var(--color-popover)) [&:is([data-swipe-direction='down'],_[data-swipe-direction='up'])]:max-h-[calc(100dvh-6rem)] [&:is([data-swipe-direction='down'],_[data-swipe-direction='up'])]:after:inset-x-0 [&:is([data-swipe-direction='down'],_[data-swipe-direction='up'])]:after:h-(--bleed) [&:is([data-swipe-direction='left'],_[data-swipe-direction='right'])]:w-3/4 [&:is([data-swipe-direction='left'],_[data-swipe-direction='right'])]:after:inset-y-0 [&:is([data-swipe-direction='left'],_[data-swipe-direction='right'])]:sm:max-w-96 [&[data-swipe-direction='down']]:after:top-full [&[data-swipe-direction='up']]:after:bottom-full [&[data-swipe-direction='left']]:after:right-full [&[data-swipe-direction='right']]:after:left-full", className)}
          {...props}
        >
          {showHandle && <DrawerHandle />}
          {children}
        </DrawerPrimitive.Content>
      </DrawerPrimitive.Positioner>
    </Portal>
  );
}

function DrawerHandle({
  className,
  ...props
}: React.ComponentProps<typeof DrawerPrimitive.Grabber>) {
  return (
    <DrawerPrimitive.Grabber
      data-slot="drawer-handle"
      className={cn("relative z-10 flex h-3 w-full shrink-0 cursor-grab justify-center transition-opacity duration-200 active:cursor-grabbing [[data-slot='drawer-content'][data-swipe-direction='down']_&]:items-end [[data-slot='drawer-content'][data-swipe-direction='up']_&]:order-last [[data-slot='drawer-content'][data-swipe-direction='up']_&]:items-start [[data-slot='drawer-content']:is([data-swipe-direction='left'],_[data-swipe-direction='right'])_&]:hidden [[data-slot='drawer-content'][data-nested-drawer-open]_&]:opacity-0 [[data-slot='drawer-content'][data-nested-drawer-swiping]_&]:opacity-100", className)}
      {...props}
    >
      <DrawerPrimitive.GrabberIndicator className="block h-1.5 w-[100px] shrink-0 rounded-2xl bg-fill-default" />
    </DrawerPrimitive.Grabber>
  );
}

function DrawerHeader({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="drawer-header" className={cn("flex shrink-0 flex-col gap-1.5 p-6 pb-0 [[data-slot='drawer-content']:is([data-swipe-direction='down'],_[data-swipe-direction='up'])_&]:text-center", className)} {...props} />
  );
}

function DrawerFooter({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="drawer-footer" className={cn("mt-auto flex shrink-0 flex-col gap-2 p-6 pt-0", className)} {...props} />
  );
}

function DrawerBody({ className, ...props }: React.ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="drawer-body" className={cn("flex min-h-0 flex-1 flex-col overflow-y-auto overscroll-contain rounded-[inherit] transition-opacity duration-300 ease-[cubic-bezier(0.45,1.005,0,1.005)] select-text [[data-slot='drawer-content'][data-nested-drawer-open]_&]:opacity-0 [[data-slot='drawer-content'][data-nested-drawer-swiping]_&]:opacity-100 [[data-slot='drawer-content'][data-swiping]_&]:select-none", className)} {...props} />
  );
}

function DrawerTitle({ className, ...props }: React.ComponentProps<typeof DrawerPrimitive.Title>) {
  return (
    <DrawerPrimitive.Title
      data-slot="drawer-title"
      className={cn("font-heading text-base font-medium text-foreground", className)}
      {...props}
    />
  );
}

function DrawerDescription({ className, ...props }: React.ComponentProps<typeof wire.p>) {
  return (
    <wire.p
      data-slot="drawer-description"
      className={cn("text-sm text-balance text-muted-foreground", className)}
      {...props}
    />
  );
}

const DrawerContext = DrawerPrimitive.Context;
const DrawerRootProvider = DrawerPrimitive.RootProvider;

export {
  Drawer,
  DrawerBody,
  DrawerClose,
  DrawerContent,
  DrawerContext,
  DrawerDescription,
  DrawerFooter,
  DrawerHandle,
  DrawerHeader,
  DrawerOverlay,
  DrawerRootProvider,
  DrawerTitle,
  DrawerTrigger,
  useDrawer,
  useDrawerContext,
  type DrawerOpenChangeDetails,
};
