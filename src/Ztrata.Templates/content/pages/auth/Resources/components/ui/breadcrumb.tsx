"use client";

import { wire } from "@wirekyt/react";
import { cn } from "cn";
import { ChevronRightIcon, MoreHorizontalIcon } from "lucide-react";
import * as React from "react";

function Breadcrumb({ className, ...props }: React.ComponentProps<typeof wire.nav>) {
  return (
    <wire.nav
      aria-label="breadcrumb"
      data-slot="breadcrumb"
      className={cn("", className)}
      {...props}
    />
  );
}

function BreadcrumbList({ className, ...props }: React.ComponentProps<typeof wire.ol>) {
  return (
    <wire.ol
      data-slot="breadcrumb-list"
      className={cn("flex flex-wrap items-center wrap-break-word text-muted-foreground gap-2 text-sm", className)}
      {...props}
    />
  );
}

function BreadcrumbItem({ className, ...props }: React.ComponentProps<typeof wire.li>) {
  return (
    <wire.li
      data-slot="breadcrumb-item"
      className={cn("inline-flex items-center gap-1.5 has-data-[slot=breadcrumb-ellipsis]:-my-0.5 [&_svg:not([class*='size-'])]:size-4", className)}
      {...props}
    />
  );
}

function BreadcrumbLink({ className, ...props }: React.ComponentProps<typeof wire.a>) {
  return (
    <wire.a
      data-slot="breadcrumb-link"
      className={cn("hover:text-foreground transition-colors", className)}
      {...props}
    />
  );
}

function BreadcrumbPage({ className, ...props }: React.ComponentProps<typeof wire.span>) {
  return (
    <wire.span
      data-slot="breadcrumb-page"
      role="link"
      aria-disabled="true"
      aria-current="page"
      className={cn("text-foreground font-normal", className)}
      {...props}
    />
  );
}

function BreadcrumbSeparator({
  children,
  className,
  ...props
}: React.ComponentProps<typeof wire.li>) {
  return (
    <wire.li
      data-slot="breadcrumb-separator"
      role="presentation"
      aria-hidden="true"
      className={cn("text-2xs inline-flex min-w-4 items-center justify-center font-medium [&>svg]:size-4 [&>svg]:rtl:-scale-x-100", className)}
      {...props}
    >
      {children ?? <ChevronRightIcon />}
    </wire.li>
  );
}

function BreadcrumbEllipsis({ className, ...props }: React.ComponentProps<typeof wire.span>) {
  return (
    <wire.span
      data-slot="breadcrumb-ellipsis"
      role="presentation"
      aria-hidden="true"
      className={cn("flex size-6 items-center justify-center text-muted-foreground in-aria-expanded:text-foreground transition-colors [&>svg]:size-4 [[data-slot='button']:hover_&]:text-foreground", className)}
      {...props}
    >
      <MoreHorizontalIcon className="size-4" />
      <span className="sr-only">More</span>
    </wire.span>
  );
}

export {
  Breadcrumb,
  BreadcrumbList,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbPage,
  BreadcrumbSeparator,
  BreadcrumbEllipsis,
};
