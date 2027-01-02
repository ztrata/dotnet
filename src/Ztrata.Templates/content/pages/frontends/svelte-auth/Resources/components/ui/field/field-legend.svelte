<script lang="ts">
  import { Fieldset as FieldsetPrimitive } from "@wirekyt/svelte/fieldset";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    variant = "legend",
    ...props
  }: ComponentProps<typeof FieldsetPrimitive.Legend> & {
    variant?: "legend" | "label";
  } = $props();
</script>

<FieldsetPrimitive.Legend
  data-slot="field-legend"
  data-variant={variant}
  class={cn("mb-5 font-medium data-[variant=label]:text-sm data-[variant=legend]:text-base", className)}
  {...props}
/>

