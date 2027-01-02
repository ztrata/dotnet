<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import { cn } from "cn";
import type { CheckboxLabelProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<CheckboxLabelProps>();
const props = useAttrs() as Omit<
  CheckboxLabelProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <CheckboxPrimitive.Label
    data-slot="checkbox-label"
    v-bind="props"
    :class="cn('text-sm leading-none font-medium select-none [[data-slot=checkbox][data-disabled]_&]:opacity-50', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.Label>
</template>
