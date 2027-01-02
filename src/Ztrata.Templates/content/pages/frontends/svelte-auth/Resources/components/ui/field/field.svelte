<script lang="ts">
  import { Field as FieldPrimitive } from "@wirekyt/svelte/field";
  import { cn } from "cn";
  import { fieldVariants } from "./variants";
  import type { ComponentProps } from "svelte";
  import type { VariantProps } from "class-variance-authority";

  let {
    class: className,
    orientation = "vertical",
    ...props
  }: ComponentProps<typeof FieldPrimitive.Root> & VariantProps<typeof fieldVariants> = $props();
</script>

<FieldPrimitive.Root
  data-slot="field"
  data-orientation={orientation}
  {...props}
  class={cn(fieldVariants({ orientation }), className)}
/>

