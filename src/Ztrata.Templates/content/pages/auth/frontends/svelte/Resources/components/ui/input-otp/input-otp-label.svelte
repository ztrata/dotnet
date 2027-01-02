<script lang="ts">
  import { PinInput } from "@wirekyt/svelte/pin-input";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    ref = $bindable(null),
    ...props
  }: ComponentProps<typeof PinInput.Label> = $props();
</script>

<PinInput.Label
  bind:ref
  data-slot="input-otp-label"
  class={cn("", className)}
  {...props}
/>

