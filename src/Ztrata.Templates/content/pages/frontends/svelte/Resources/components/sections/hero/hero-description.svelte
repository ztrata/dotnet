<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"p">>, "as"> = $props();
</script>

<Wire
  as="p"
  data-slot="hero-description"
  {...props}
  class={cn("max-w-prose text-sm text-pretty text-muted-foreground md:text-base", className)}
>
  {@render children?.()}
</Wire>
