<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import { CheckIcon } from "@lucide/vue";
import { cn } from "cn";
import type { CheckboxIndicatorProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<CheckboxIndicatorProps>();
const props = useAttrs() as Omit<
  CheckboxIndicatorProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <CheckboxPrimitive.Indicator
    data-slot="checkbox-indicator"
    v-bind="props"
    :class="cn('grid place-content-center text-current transition-none [&>svg]:size-3.5', className)"
  >
    <template v-if="$slots.render" #render="scope">
      <slot name="render" v-bind="scope" />
    </template>
    <template #default>
      <template v-if="$slots.default"><slot /></template>
      <template v-else>
        <CheckIcon />
      </template>
    </template>
  </CheckboxPrimitive.Indicator>
</template>
