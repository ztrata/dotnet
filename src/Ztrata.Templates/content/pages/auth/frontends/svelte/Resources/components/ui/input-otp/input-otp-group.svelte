<script lang="ts">
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    ref = $bindable(null),
    ...props
  }: Omit<ComponentProps<typeof Wire<"div">>, "as"> = $props();
</script>

<Wire
  as="div"
  bind:ref
  data-slot="input-otp-group"
  class={cn("flex items-center rounded-lg outline-1 -outline-offset-1 outline-field-border outline-solid has-aria-invalid:ring-2 has-aria-invalid:ring-destructive/20 has-aria-invalid:outline-destructive dark:has-aria-invalid:ring-destructive/40 dark:has-aria-invalid:outline-destructive/50", className)}
  {...props}
/>

