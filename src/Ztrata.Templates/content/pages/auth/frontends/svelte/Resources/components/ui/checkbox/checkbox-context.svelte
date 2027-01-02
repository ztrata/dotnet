<script lang="ts">
  import { Checkbox as CheckboxPrimitive } from "@wirekyt/svelte/checkbox";
  import type { ComponentProps } from "svelte";

  let props: ComponentProps<typeof CheckboxPrimitive.Context> = $props();
</script>

<CheckboxPrimitive.Context {...props} />

