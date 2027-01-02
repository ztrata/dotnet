<script lang="ts">
  import { Field as FieldPrimitive } from "@wirekyt/svelte/field";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let { class: className, ...props }: ComponentProps<typeof FieldPrimitive.HelperText> = $props();
</script>

<FieldPrimitive.HelperText data-slot="field-description" {...props} class={cn("text-start text-sm leading-5 font-normal text-muted-foreground [[data-variant=label]+&]:-mt-4 [[data-variant=legend]+&]:-mt-3.5 last:mt-0 nth-last-2:-mt-1 [&>a]:underline [&>a]:underline-offset-4 [&>a:hover]:text-primary [[data-slot='field'][data-orientation='horizontal']_&]:text-balance [[data-slot='field']:has([data-horizontal])_&]:text-balance", className)} />

