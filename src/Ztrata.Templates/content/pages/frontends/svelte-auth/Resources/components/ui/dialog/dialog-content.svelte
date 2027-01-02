<script lang="ts">
  import { Portal } from "@wirekyt/svelte/portal";
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import { XIcon } from "@lucide/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  import { Button } from "@/components/ui/button";
  import DialogOverlay from "./dialog-overlay.svelte";

  let {
    class: className,
    children,
    showCloseButton = true,
    ...props
  }: ComponentProps<typeof DialogPrimitive.Content> & {
    showCloseButton?: boolean;
  } = $props();
</script>

<Portal>
  <DialogOverlay />
  <DialogPrimitive.Positioner class="fixed inset-0 z-50 flex items-center justify-center">
    <DialogPrimitive.Content
      data-slot="dialog-content"
      class={cn("fixed top-1/2 left-1/2 z-50 grid w-full max-w-[calc(100%-2rem)] -translate-x-1/2 -translate-y-1/2 gap-6 rounded-4xl bg-popover p-6 text-sm text-popover-foreground shadow-(--shadow-dialog) ring-1 ring-border duration-100 outline-none sm:max-w-md data-open:animate-in data-open:fade-in-0 data-open:zoom-in-95 data-closed:animate-out data-closed:fade-out-0 data-closed:zoom-out-95", className)}
      {...props}
    >
      {@render children?.()}
      {#if showCloseButton}
        <DialogPrimitive.CloseTrigger data-slot="dialog-close">
          {#snippet render(closeProps)}
            <Button
              {...closeProps()}
              variant="ghost"
              class="absolute top-4 right-4"
              size="icon-sm"
            >
              <XIcon />
              <span class="sr-only">Close</span>
            </Button>
          {/snippet}
        </DialogPrimitive.CloseTrigger>
      {/if}
    </DialogPrimitive.Content>
  </DialogPrimitive.Positioner>
</Portal>

