<script lang="ts">
  import { PinInput } from "@wirekyt/svelte/pin-input";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    children,
    ref = $bindable(null),
    value = $bindable(),
    ...props
  }: ComponentProps<typeof PinInput.Root> = $props();
</script>

<PinInput.Root
  bind:ref
  bind:value
  data-slot="input-otp"
  class={cn("disabled:cursor-not-allowed", className)}
  {...props}
>
  <PinInput.Control data-slot="input-otp-control" class="flex items-center gap-2 has-disabled:opacity-50">
    {@render children?.()}
  </PinInput.Control>
  <PinInput.HiddenInput />
</PinInput.Root>

