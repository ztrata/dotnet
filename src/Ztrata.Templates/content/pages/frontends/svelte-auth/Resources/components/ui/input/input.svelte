<script lang="ts">
  import { Field } from "@wirekyt/svelte/field";
  import { cn } from "cn";
  import { inputVariants } from "./variants";
  import type { VariantProps } from "class-variance-authority";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    type,
    "data-size": dataSize = "default",
    ...props
  }: ComponentProps<typeof Field.Input> & {
    "data-size"?: VariantProps<typeof inputVariants>["size"];
  } = $props();
</script>

<Field.Input
  {type}
  data-slot="input"
  data-size={dataSize}
  class={cn(inputVariants({ size: dataSize }), className)}
  {...props}
/>

