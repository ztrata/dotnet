<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<
    ComponentProps<typeof Wire<"div">>,
    "as"
  > = $props();
</script>

<Wire as="div" data-slot="field-label" class={cn("flex w-fit items-center gap-2 text-sm font-medium [[data-slot='field'][data-disabled='true']_&]:opacity-50", className)} {...props}>
  {@render children?.()}
</Wire>

