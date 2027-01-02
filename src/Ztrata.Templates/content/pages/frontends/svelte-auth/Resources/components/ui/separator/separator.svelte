<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    orientation = "horizontal",
    decorative = true,
    ref = $bindable(null),
    ...props
  }: Omit<ComponentProps<typeof Wire<"div">>, "as"> & {
    orientation?: "horizontal" | "vertical";
    decorative?: boolean;
  } = $props();
</script>

<Wire
  as="div"
  bind:ref
  data-slot="separator"
  role={decorative ? "none" : "separator"}
  aria-orientation={decorative ? undefined : orientation}
  data-orientation={orientation}
  class={cn(
    "bg-border shrink-0",
    orientation === "vertical" ? "-mx-[0.5px] w-px self-stretch" : "-my-[0.5px] h-px w-full",
    className,
  )}
  {...props}
/>

