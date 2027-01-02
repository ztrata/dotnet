<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import type { CheckboxHiddenInputProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<CheckboxHiddenInputProps>();
const props = useAttrs() as Omit<CheckboxHiddenInputProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <CheckboxPrimitive.HiddenInput v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.HiddenInput>
</template>
