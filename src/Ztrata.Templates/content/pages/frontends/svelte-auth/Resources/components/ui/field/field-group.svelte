<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<
    ComponentProps<typeof Wire<"div">>,
    "as"
  > = $props();
</script>

<Wire as="div" data-slot="field-group" class={cn("flex w-full flex-col gap-5 data-[slot=checkbox-group]:gap-3 *:data-[slot=field-group]:gap-4", className)} {...props}>
  {@render children?.()}
</Wire>

