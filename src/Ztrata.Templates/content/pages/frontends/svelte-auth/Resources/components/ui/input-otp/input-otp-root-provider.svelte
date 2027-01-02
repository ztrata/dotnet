<script lang="ts">
  import { PinInput } from "@wirekyt/svelte/pin-input";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof PinInput.RootProvider> = $props();
</script>

<PinInput.RootProvider {...props} />

