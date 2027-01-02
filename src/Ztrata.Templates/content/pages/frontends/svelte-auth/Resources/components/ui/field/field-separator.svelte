<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import { Separator } from "@/components/ui/separator";
  import type { ComponentProps } from "svelte";

  let { class: className, children, ...props }: Omit<
    ComponentProps<typeof Wire<"div">>,
    "as"
  > = $props();
</script>

<Wire
  as="div"
  data-slot="field-separator"
  data-content={!!children}
  class={cn("relative h-5 text-sm [[data-slot='field-group'][data-variant='outline']_&]:-mb-2", className)}
  {...props}
>
  <Separator class="absolute inset-0 top-1/2" />
  {#if children}
    <Wire as="span" class="relative mx-auto block w-fit bg-background px-2 text-muted-foreground empty:hidden" data-slot="field-separator-content">
      {@render children()}
    </Wire>
  {/if}
</Wire>

