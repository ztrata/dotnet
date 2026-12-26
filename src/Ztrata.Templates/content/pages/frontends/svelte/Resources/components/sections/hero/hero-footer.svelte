<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"footer">>, "as"> = $props();
</script>

<Wire
  as="footer"
  data-slot="hero-footer"
  {...props}
  class={cn("flex min-w-0 flex-col gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)] [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:col-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:row-start-2", className)}
>
  {@render children?.()}
</Wire>
