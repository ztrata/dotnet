<script lang="ts">
  import { Checkbox as CheckboxPrimitive } from "@wirekyt/svelte/checkbox";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, ...props }: ComponentProps<typeof CheckboxPrimitive.Label> = $props();
</script>

<CheckboxPrimitive.Label data-slot="checkbox-label" {...props} class={cn("text-sm leading-none font-medium select-none [[data-slot='checkbox'][data-disabled]_&]:opacity-50", className)} />

