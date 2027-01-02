<script lang="ts">
  import { Field as FieldPrimitive } from "@wirekyt/svelte/field";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    children,
    ...props
  }: Omit<ComponentProps<typeof FieldPrimitive.Indicator>, "type"> = $props();
</script>

<FieldPrimitive.Indicator
  type="required"
  data-slot="field-required-indicator"
  {...props}
  class={cn("text-destructive", className)}
>
  {#if children}{@render children()}{:else}*{/if}
</FieldPrimitive.Indicator>
