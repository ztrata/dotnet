<script lang="ts">
  import { Field } from "@wirekyt/svelte/field";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    ref = $bindable(null),
    ...props
  }: ComponentProps<typeof Field.Label> = $props();
</script>

<Field.Label bind:ref data-slot="label" class={cn("[[data-slot='field']:has(:disabled,_[data-disabled])_&]:pointer-events-none [[data-slot='field']:has(:disabled,_[data-disabled])_&]:opacity-50 flex items-center gap-2 text-sm leading-none font-medium select-none group-data-[disabled=true]:pointer-events-none group-data-[disabled=true]:opacity-50 group-data-disabled/field:pointer-events-none group-data-disabled/field:opacity-50 peer-disabled:cursor-not-allowed peer-disabled:opacity-50 peer-data-disabled:cursor-not-allowed peer-data-disabled:opacity-50", className)} {...props} />

