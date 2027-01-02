<script lang="ts">
  import { Checkbox as CheckboxPrimitive } from "@wirekyt/svelte/checkbox";
  import { CheckIcon } from "@lucide/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    children,
    ...props
  }: ComponentProps<typeof CheckboxPrimitive.Indicator> = $props();
</script>

<CheckboxPrimitive.Indicator
  data-slot="checkbox-indicator"
  {...props}
  class={cn("grid place-content-center text-current transition-none [&>svg]:size-3.5", className)}
>
  {#if children}
    {@render children()}
  {:else}
    <CheckIcon />
  {/if}
</CheckboxPrimitive.Indicator>

