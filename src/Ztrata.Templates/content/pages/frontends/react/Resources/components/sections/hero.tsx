"use client";

import { wire } from "@wirekyt/react";
import { cn } from "cn";
import type { ComponentProps } from "react";

type HeroProps = ComponentProps<typeof wire.section> & {
  layout?: "stacked" | "split" | "split-header";
  align?: "center" | "start";
};

function Hero({ layout = "stacked", align, className, children, ...props }: HeroProps) {
  return (
    <wire.section
      data-slot="hero"
      data-layout={layout}
      data-align={align}
      className={cn("relative isolate px-6 py-16 [--hero-align:center] md:px-12 lg:py-24 [&[data-layout='split-header']:not([data-align])]:[--hero-align:start] [&[data-align='start']]:[--hero-align:start] [&[data-layout='split']:not([data-align])]:lg:[--hero-align:start]", className)}
      {...props}
    >
      <div data-slot="hero-container" className="mx-auto grid w-full max-w-6xl grid-cols-1 gap-10 md:gap-12 lg:gap-16 [[data-slot='hero'][data-layout='split']_>_&:has(>_[data-slot='hero-media'])]:lg:grid-cols-2 [[data-slot='hero'][data-layout='split']_>_&:has(>_[data-slot='hero-media'])]:lg:items-center">
        {children}
      </div>
    </wire.section>
  );
}

function HeroHeader({ className, ...props }: ComponentProps<typeof wire.header>) {
  return (
    <wire.header data-slot="hero-header" className={cn("flex min-w-0 flex-col w-full max-w-5xl gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)] [justify-self:var(--hero-align)] [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_:not(&,_[data-slot='hero-media'],_[data-slot='hero-footer'],_[data-slot='hero-background'])]:lg:col-span-full [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:col-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:row-start-1 [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:grid [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:max-w-none [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:items-center [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:gap-x-16", className)} {...props} />
  );
}

function HeroTitle({ className, ...props }: ComponentProps<typeof wire.h1>) {
  return <wire.h1 data-slot="hero-title" className={cn("font-heading text-3xl font-medium text-balance tracking-tight md:text-4xl lg:text-6xl [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_[data-slot='hero-header']:has(>_[data-slot='hero-body'])_>_:not(&,_[data-slot='hero-body'])]:lg:col-span-full", className)} {...props} />;
}

function HeroBody({ className, ...props }: ComponentProps<typeof wire.div>) {
  return <wire.div data-slot="hero-body" className={cn("flex min-w-0 flex-col gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)]", className)} {...props} />;
}

function HeroDescription({ className, ...props }: ComponentProps<typeof wire.p>) {
  return (
    <wire.p
      data-slot="hero-description"
      className={cn("max-w-prose text-sm text-pretty text-muted-foreground md:text-base", className)}
      {...props}
    />
  );
}

function HeroActions({ className, ...props }: ComponentProps<typeof wire.div>) {
  return (
    <wire.div data-slot="hero-actions" className={cn("mt-2 flex w-full flex-wrap items-center gap-3 [justify-content:var(--hero-align)]", className)} {...props} />
  );
}

function HeroMedia({ className, ...props }: ComponentProps<typeof wire.div>) {
  return <wire.div data-slot="hero-media" className={cn("relative min-w-0 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']_>_&]:lg:col-start-2 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']_>_&]:lg:row-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media']):has(>_[data-slot='hero-footer'])_>_&]:lg:row-span-2", className)} {...props} />;
}

function HeroFooter({ className, ...props }: ComponentProps<typeof wire.footer>) {
  return (
    <wire.footer data-slot="hero-footer" className={cn("flex min-w-0 flex-col gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)] [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:col-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:row-start-2", className)} {...props} />
  );
}

function HeroBackground({ className, ...props }: ComponentProps<typeof wire.div>) {
  return (
    <wire.div
      data-slot="hero-background"
      className={cn("pointer-events-none absolute inset-0 -z-10 overflow-clip", className)}
      {...props}
      aria-hidden="true"
    />
  );
}

export {
  Hero,
  HeroActions,
  HeroBackground,
  HeroBody,
  HeroDescription,
  HeroFooter,
  HeroHeader,
  HeroMedia,
  HeroTitle,
};
