<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import { buttonVariants } from "./variants";
  import type { VariantProps } from "class-variance-authority";
  import type { ComponentProps } from "svelte";

  let {
    ref = $bindable(null),
    class: className,
    variant = "default",
    size = "default",
    render,
    children,
    ...props
  }: Omit<ComponentProps<typeof Wire<"button">>, "as"> & VariantProps<typeof buttonVariants> =
    $props();
</script>

<Wire
  as="button"
  bind:ref
  data-slot="button"
  data-variant={variant}
  data-size={size}
  {render}
  {...props}
  class={cn(buttonVariants({ className, size, variant }))}
>
  {@render children?.()}
</Wire>

