<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import { cn } from "cn";
import type { CheckboxControlProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<CheckboxControlProps>();
const props = useAttrs() as Omit<
  CheckboxControlProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <CheckboxPrimitive.Control
    data-slot="checkbox-control"
    v-bind="props"
    :class="cn('relative flex size-4 shrink-0 items-center justify-center rounded-[5px] border border-transparent bg-fill-hover outline-none transition-shadow group-has-disabled/field:opacity-50 after:absolute after:-inset-x-3 after:-inset-y-2 focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/30 data-focus-visible:border-ring data-focus-visible:ring-3 data-focus-visible:ring-ring/30 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20 aria-invalid:aria-checked:border-primary dark:aria-invalid:border-destructive/50 dark:aria-invalid:ring-destructive/40 dark:aria-invalid:aria-checked:border-primary data-checked:border-primary data-checked:bg-primary data-checked:text-primary-foreground data-indeterminate:text-muted-foreground group-has-[:focus-visible]/field-label:ring-0 group-has-[:focus-visible]/field-label:not-data-checked:border-transparent group-has-[:focus-visible]/field-label:data-checked:border-primary data-checked:focus-visible:border-primary data-checked:data-focus-visible:border-primary data-disabled:cursor-not-allowed data-disabled:opacity-50 [[data-slot=field]:has(:disabled,_[data-disabled])_&]:opacity-50 [[data-slot=field-label]:has(:focus-visible)_&]:ring-0 [[data-slot=field-label]:has(:focus-visible)_&]:not-data-checked:border-transparent [[data-slot=field-label]:has(:focus-visible)_&]:data-checked:border-primary', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.Control>
</template>
