<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"div">>, "as"> = $props();
</script>

<Wire
  as="div"
  data-slot="hero-background"
  {...props}
  class={cn("pointer-events-none absolute inset-0 -z-10 overflow-clip", className)}
  aria-hidden="true"
>
  {@render children?.()}
</Wire>
