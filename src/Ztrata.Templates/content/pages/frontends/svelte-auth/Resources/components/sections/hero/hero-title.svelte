<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"h1">>, "as"> = $props();
</script>

<Wire
  as="h1"
  data-slot="hero-title"
  {...props}
  class={cn("font-heading text-3xl font-medium text-balance tracking-tight md:text-4xl lg:text-6xl [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_[data-slot='hero-header']:has(>_[data-slot='hero-body'])_>_:not(&,_[data-slot='hero-body'])]:lg:col-span-full", className)}
>
  {@render children?.()}
</Wire>
