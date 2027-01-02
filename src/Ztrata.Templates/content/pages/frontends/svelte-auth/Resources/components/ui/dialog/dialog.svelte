<script lang="ts">
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof DialogPrimitive.Root> = $props();
</script>

<DialogPrimitive.Root lazyMount unmountOnExit {...props} />

