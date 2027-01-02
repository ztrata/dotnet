<script lang="ts">
  import { PinInput } from "@wirekyt/svelte/pin-input";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof PinInput.Context> = $props();
</script>

<PinInput.Context {...props} />

