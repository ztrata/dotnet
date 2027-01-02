<script lang="ts">
  import { Dialog as DialogPrimitive } from "@wirekyt/svelte/dialog";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof DialogPrimitive.RootProvider> = $props();
</script>

<DialogPrimitive.RootProvider {...props} />

