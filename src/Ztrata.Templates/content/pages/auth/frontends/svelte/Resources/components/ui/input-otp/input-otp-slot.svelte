<script lang="ts">
  import { PinInput } from "@wirekyt/svelte/pin-input";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    ref = $bindable(null),
    ...props
  }: ComponentProps<typeof PinInput.Input> = $props();
</script>

<PinInput.Input
  bind:ref
  data-slot="input-otp-slot"
  class={cn("relative flex size-8 items-center justify-center border-field-border bg-field text-center text-xs outline-1 -outline-offset-1 outline-transparent transition-[color,box-shadow,outline-color] duration-200 outline-solid first:rounded-l-lg last:rounded-r-lg data-[active=true]:z-10 data-[active=true]:ring-2 data-[active=true]:ring-ring/30 data-[active=true]:outline-ring data-[active=true]:aria-invalid:ring-destructive/20 data-[active=true]:aria-invalid:outline-destructive dark:data-[active=true]:aria-invalid:ring-destructive/40 dark:data-[active=true]:aria-invalid:outline-destructive/50 [&:not(:last-child)]:border-r", className)}
  {...props}
/>

