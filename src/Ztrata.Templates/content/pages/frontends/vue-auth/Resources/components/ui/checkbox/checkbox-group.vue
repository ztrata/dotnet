<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import type { CheckboxGroupProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<CheckboxGroupProps>();
const props = useAttrs() as Omit<CheckboxGroupProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <CheckboxPrimitive.Group v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.Group>
</template>
