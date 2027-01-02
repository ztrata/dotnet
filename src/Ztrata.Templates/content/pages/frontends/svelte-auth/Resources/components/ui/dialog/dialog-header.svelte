<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<
    ComponentProps<typeof Wire<"div">>,
    "as"
  > = $props();
</script>

<Wire as="div" data-slot="dialog-header" class={cn("flex flex-col gap-1.5", className)} {...props}>
  {@render children?.()}
</Wire>

