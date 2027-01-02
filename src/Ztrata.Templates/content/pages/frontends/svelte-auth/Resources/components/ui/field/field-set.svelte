<script lang="ts">
  import { Fieldset as FieldsetPrimitive } from "@wirekyt/svelte/fieldset";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, ...props }: ComponentProps<typeof FieldsetPrimitive.Root> = $props();
</script>

<FieldsetPrimitive.Root data-slot="field-set" {...props} class={cn("flex flex-col gap-5", className)} />

