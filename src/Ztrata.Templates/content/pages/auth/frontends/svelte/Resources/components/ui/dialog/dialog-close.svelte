<script lang="ts">
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof DialogPrimitive.CloseTrigger> = $props();
</script>

<DialogPrimitive.CloseTrigger data-slot="dialog-close" {...props} />

