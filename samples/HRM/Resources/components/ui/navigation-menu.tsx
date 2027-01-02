"use client";

import { NavigationMenu as NavigationMenuPrimitive } from "@wirekyt/react/navigation-menu";
import { cva } from "class-variance-authority";
import { cn } from "cn";
import { ChevronDownIcon } from "lucide-react";
import * as React from "react";

function useIsClient() {
  const [isClient, setIsClient] = React.useState(false);
  React.useEffect(() => setIsClient(true), []);
  return isClient;
}

function NavigationMenu({
  className,
  children,
  viewport = true,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Root> & {
  viewport?: boolean;
}) {
  const isClient = useIsClient();
  if (!isClient) return null;

  return (
    <NavigationMenuPrimitive.Root
      data-slot="navigation-menu"
      data-viewport={viewport}
      className={cn("relative flex max-w-max flex-1 items-center justify-center group/navigation-menu", className)}
      {...props}
    >
      {children}
      {viewport && <NavigationMenuViewport />}
    </NavigationMenuPrimitive.Root>
  );
}

function NavigationMenuList({
  className,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.List>) {
  return (
    <NavigationMenuPrimitive.List
      data-slot="navigation-menu-list"
      className={cn("flex flex-1 list-none items-center justify-center gap-0 group", className)}
      {...props}
    />
  );
}

function NavigationMenuItem({
  className,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Item>) {
  return (
    <NavigationMenuPrimitive.Item
      data-slot="navigation-menu-item"
      className={cn("relative", className)}
      {...props}
    />
  );
}

const navigationMenuTriggerStyle = cva("inline-flex h-8 w-max items-center justify-center rounded-md px-3 text-sm font-medium transition-all outline-none hover:bg-fill-hover focus-visible:bg-fill-hover focus-visible:ring-3 focus-visible:ring-ring/30 focus-visible:outline-1 disabled:pointer-events-none disabled:opacity-50 data-open:bg-fill-default data-open:hover:bg-fill-hover data-popup-open:bg-fill-default data-popup-open:hover:bg-fill-hover group/navigation-menu-trigger");

function NavigationMenuTrigger({
  className,
  children,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Trigger>) {
  return (
    <NavigationMenuPrimitive.Trigger
      data-slot="navigation-menu-trigger"
      className={cn(navigationMenuTriggerStyle(), "group", className)}
      {...props}
    >
      {children} <ChevronDownIcon className="ml-1.5 size-3.5 text-muted-foreground transition duration-300 group-data-open/navigation-menu-trigger:rotate-180 group-data-popup-open/navigation-menu-trigger:rotate-180" aria-hidden="true" />
    </NavigationMenuPrimitive.Trigger>
  );
}

function NavigationMenuContent({
  className,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Content>) {
  return (
    <NavigationMenuPrimitive.Content
      data-slot="navigation-menu-content"
      className={cn("start-0 top-0 w-full p-1 transition-[opacity,transform,translate] duration-[0.35s] ease-[cubic-bezier(0.22,1,0.36,1)] group-data-[viewport=false]/navigation-menu:top-full group-data-[viewport=false]/navigation-menu:mt-1.5 group-data-[viewport=false]/navigation-menu:overflow-hidden group-data-[viewport=false]/navigation-menu:rounded-lgx group-data-[viewport=false]/navigation-menu:bg-popover group-data-[viewport=false]/navigation-menu:text-popover-foreground group-data-[viewport=false]/navigation-menu:shadow-(--shadow-popover) group-data-[viewport=false]/navigation-menu:ring-1 group-data-[viewport=false]/navigation-menu:ring-border group-data-[viewport=false]/navigation-menu:data-open:animate-in group-data-[viewport=false]/navigation-menu:data-open:fade-in-0 group-data-[viewport=false]/navigation-menu:data-open:zoom-in-90 group-data-[viewport=false]/navigation-menu:data-closed:animate-out group-data-[viewport=false]/navigation-menu:data-closed:fade-out-0 group-data-[viewport=false]/navigation-menu:data-closed:zoom-out-90 group-data-[viewport=false]/navigation-menu:data-closed:duration-150 **:data-[slot=navigation-menu-link]:focus:ring-0 **:data-[slot=navigation-menu-link]:focus:outline-none md:absolute md:w-auto [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-open:animate-in [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-open:fade-in [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-closed:animate-out [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-closed:fade-out [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=right]:data-open:slide-in-from-right-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=right]:data-closed:slide-out-to-left-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=left]:data-open:slide-in-from-left-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=left]:data-closed:slide-out-to-right-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=down]:data-open:slide-in-from-bottom-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=down]:data-closed:slide-out-to-top-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=up]:data-open:slide-in-from-top-52 [[data-slot='navigation-menu-viewport']_&[data-activation-direction]]:data-[activation-direction=up]:data-closed:slide-out-to-bottom-52", className)}
      {...props}
    />
  );
}

function NavigationMenuViewport({
  className,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Viewport>) {
  return (
    <NavigationMenuPrimitive.ViewportPositioner
      className={cn("absolute start-(--viewport-x) top-full isolate z-50 flex justify-center")}
    >
      <NavigationMenuPrimitive.Viewport
        data-slot="navigation-menu-viewport"
        className={cn("relative mt-1.5 h-(--viewport-height) w-full overflow-hidden rounded-lgx bg-popover text-popover-foreground shadow-(--shadow-popover) ring-1 ring-border transition-[width,height] duration-300 data-open:animate-in data-open:fade-in-0 data-open:zoom-in-90 data-closed:animate-out data-closed:fade-out-0 data-closed:zoom-out-90 data-closed:duration-150 md:w-(--viewport-width) [&[data-navigation-menu-viewport]]:-mt-0.5", className)}
        {...props}
      />
    </NavigationMenuPrimitive.ViewportPositioner>
  );
}

function NavigationMenuLink({
  className,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Link>) {
  return (
    <NavigationMenuPrimitive.Link
      data-slot="navigation-menu-link"
      className={cn("flex h-8 items-center gap-2 rounded-lg px-3 py-1.5 text-sm font-medium transition-all outline-none hover:bg-fill-hover focus-visible:bg-fill-hover focus-visible:ring-3 focus-visible:ring-ring/30 focus-visible:outline-1 data-[active=true]:bg-fill-default data-[active=true]:hover:bg-fill-hover data-[active=true]:focus-visible:bg-fill-hover data-[current]:bg-fill-default data-[current]:hover:bg-fill-hover data-[current]:focus-visible:bg-fill-hover in-data-[slot=navigation-menu-content]:h-auto in-data-[slot=navigation-menu-content]:w-full in-data-[slot=navigation-menu-content]:px-2 in-data-[slot=navigation-menu-content]:font-normal [&_svg:not([class*='size-'])]:size-4", className)}
      {...props}
    />
  );
}

function NavigationMenuIndicator({
  className,
  ...props
}: React.ComponentProps<typeof NavigationMenuPrimitive.Indicator>) {
  return (
    <NavigationMenuPrimitive.Indicator
      data-slot="navigation-menu-indicator"
      className={cn("top-full z-1 flex h-1.5 items-end justify-center overflow-hidden data-[state=visible]:animate-in data-[state=hidden]:animate-out data-[state=hidden]:fade-out data-[state=visible]:fade-in", className)}
      {...props}
    >
      <div className="relative top-[60%] h-2 w-2 rotate-45 rounded-tl-sm bg-border shadow-md" />
    </NavigationMenuPrimitive.Indicator>
  );
}

const NavigationMenuContext = NavigationMenuPrimitive.Context;
const NavigationMenuRootProvider = NavigationMenuPrimitive.RootProvider;

export {
  NavigationMenu,
  NavigationMenuList,
  NavigationMenuItem,
  NavigationMenuContent,
  NavigationMenuTrigger,
  NavigationMenuLink,
  NavigationMenuIndicator,
  NavigationMenuViewport,
  navigationMenuTriggerStyle,
  NavigationMenuContext,
  NavigationMenuRootProvider,
};

export { useNavigationMenu, useNavigationMenuContext } from "@wirekyt/react/navigation-menu";
