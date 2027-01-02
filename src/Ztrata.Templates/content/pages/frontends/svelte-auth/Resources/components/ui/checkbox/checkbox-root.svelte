<script lang="ts">
  import { Checkbox as CheckboxPrimitive } from "@wirekyt/svelte/checkbox";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    checked = $bindable(),
    ...props
  }: ComponentProps<typeof CheckboxPrimitive.Root> = $props();
</script>

<CheckboxPrimitive.Root
  data-slot="checkbox"
  bind:checked
  {...props}
  class={cn("inline-flex items-center gap-2 data-[disabled]:opacity-50", className)}
/>

