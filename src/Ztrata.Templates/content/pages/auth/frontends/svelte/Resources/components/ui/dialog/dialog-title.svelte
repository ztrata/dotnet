<script lang="ts">
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, ...props }: ComponentProps<typeof DialogPrimitive.Title> = $props();
</script>

<DialogPrimitive.Title data-slot="dialog-title" {...props} class={cn("font-heading text-base leading-none font-medium", className)} />

