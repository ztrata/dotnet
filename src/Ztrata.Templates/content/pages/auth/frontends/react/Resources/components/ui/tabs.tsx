"use client";

import { Tabs as TabsPrimitive } from "@wirekyt/react/tabs";
import { cn } from "cn";
import type { ComponentProps } from "react";

const Tabs = (props: ComponentProps<typeof TabsPrimitive.Root>) => (
  <TabsPrimitive.Root data-slot="tabs" {...props} />
);

const TabsList = ({
  className,
  ...props
}: ComponentProps<typeof TabsPrimitive.List>) => (
  <TabsPrimitive.List
    data-slot="tabs-list"
    className={cn(
      "inline-flex items-center gap-1 rounded-lg bg-neutral-100 p-1 dark:bg-neutral-800",
      className,
    )}
    {...props}
  />
);

const TabsTrigger = ({
  className,
  ...props
}: ComponentProps<typeof TabsPrimitive.Trigger>) => (
  <TabsPrimitive.Trigger
    data-slot="tabs-trigger"
    className={cn(
      "inline-flex items-center gap-1.5 rounded-md px-3.5 py-1.5 text-sm transition-colors focus-visible:ring-2 focus-visible:ring-ring disabled:pointer-events-none disabled:opacity-50",
      "aria-selected:bg-white aria-selected:shadow-xs dark:aria-selected:bg-neutral-700 dark:aria-selected:text-neutral-100",
      "aria-[selected=false]:text-neutral-500 aria-[selected=false]:hover:bg-neutral-200/60 aria-[selected=false]:hover:text-black dark:aria-[selected=false]:text-neutral-400 dark:aria-[selected=false]:hover:bg-neutral-700/60",
      className,
    )}
    {...props}
  />
);

export { Tabs, TabsList, TabsTrigger };
