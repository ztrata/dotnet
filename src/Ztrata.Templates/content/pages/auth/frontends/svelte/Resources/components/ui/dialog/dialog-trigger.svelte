<script lang="ts">
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof DialogPrimitive.Trigger> = $props();
</script>

<DialogPrimitive.Trigger data-slot="dialog-trigger" {...props} />

