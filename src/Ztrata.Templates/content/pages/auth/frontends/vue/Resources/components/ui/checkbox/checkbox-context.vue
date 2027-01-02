<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import type { CheckboxContextProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<CheckboxContextProps>();
const props = useAttrs() as Omit<CheckboxContextProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <CheckboxPrimitive.Context v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.Context>
</template>
