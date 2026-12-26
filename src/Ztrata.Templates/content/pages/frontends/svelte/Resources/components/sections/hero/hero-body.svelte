<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<ComponentProps<typeof Wire<"div">>, "as"> = $props();
</script>

<Wire
  as="div"
  data-slot="hero-body"
  {...props}
  class={cn("flex min-w-0 flex-col gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)]", className)}
>
  {@render children?.()}
</Wire>
