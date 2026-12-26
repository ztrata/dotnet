<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"header">>, "as"> = $props();
</script>

<Wire
  as="header"
  data-slot="hero-header"
  {...props}
  class={cn("flex min-w-0 flex-col w-full max-w-5xl gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)] [justify-self:var(--hero-align)] [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_:not(&,_[data-slot='hero-media'],_[data-slot='hero-footer'],_[data-slot='hero-background'])]:lg:col-span-full [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:col-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:row-start-1 [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:grid [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:max-w-none [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:items-center [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:gap-x-16", className)}
>
  {@render children?.()}
</Wire>
