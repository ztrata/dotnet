<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<
    ComponentProps<typeof Wire<"div">>,
    "as"
  > = $props();
</script>

<Wire as="div" data-slot="field-content" class={cn("flex flex-1 flex-col gap-1 leading-5", className)} {...props}>
  {@render children?.()}
</Wire>

