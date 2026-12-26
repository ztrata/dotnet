<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"div">>, "as"> = $props();
</script>

<Wire
  as="div"
  data-slot="hero-actions"
  {...props}
  class={cn("mt-2 flex w-full flex-wrap items-center gap-3 [justify-content:var(--hero-align)]", className)}
>
  {@render children?.()}
</Wire>
