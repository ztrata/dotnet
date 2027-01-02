<script lang="ts">
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, ...props }: ComponentProps<typeof DialogPrimitive.Backdrop> = $props();
</script>

<DialogPrimitive.Backdrop data-slot="dialog-overlay" {...props} class={cn("fixed inset-0 isolate z-50 bg-black/30 duration-100 supports-backdrop-filter:backdrop-blur-sm data-open:animate-in data-open:fade-in-0 data-closed:animate-out data-closed:fade-out-0", className)} />

