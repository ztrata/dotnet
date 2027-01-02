<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"div">>, "as"> = $props();
</script>

<Wire
  as="div"
  data-slot="hero-media"
  {...props}
  class={cn("relative min-w-0 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']_>_&]:lg:col-start-2 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']_>_&]:lg:row-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media']):has(>_[data-slot='hero-footer'])_>_&]:lg:row-span-2", className)}
>
  {@render children?.()}
</Wire>
