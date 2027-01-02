<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { useFieldContext } from "@wirekyt/vue/field";
import { cn } from "cn";
import type { FieldRequiredIndicatorProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldRequiredIndicatorProps>();
const props = useAttrs() as Omit<
  FieldRequiredIndicatorProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
const field = useFieldContext();
</script>

<template>
  <wire.span
    v-if="field?.required"
    aria-hidden="true"
    data-slot="field-required-indicator"
    v-bind="props"
    :class="cn('text-destructive', className)"
  >
    <slot>*</slot>
  </wire.span>
  <slot v-else name="fallback" />
</template>
