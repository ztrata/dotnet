<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import type { CheckboxRootProviderProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<CheckboxRootProviderProps>();
const props = useAttrs() as Omit<CheckboxRootProviderProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <CheckboxPrimitive.RootProvider v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.RootProvider>
</template>
