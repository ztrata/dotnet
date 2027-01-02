<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  import { Button } from "@/components/ui/button";

  let {
    class: className,
    showCloseButton = false,
    children,
    ...props
  }: Omit<ComponentProps<typeof Wire<"div">>, "as"> & {
    showCloseButton?: boolean;
  } = $props();
</script>

<Wire as="div" data-slot="dialog-footer" class={cn("flex flex-col-reverse gap-2 sm:flex-row sm:justify-end", className)} {...props}>
  {@render children?.()}
  {#if showCloseButton}
    <DialogPrimitive.CloseTrigger>
      {#snippet render(closeProps)}
        <Button {...closeProps()} variant="outline">Close</Button>
      {/snippet}
    </DialogPrimitive.CloseTrigger>
  {/if}
</Wire>

