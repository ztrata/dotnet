<script setup lang="ts">
import { useAttrs } from "vue";
import { PinInput } from "@wirekyt/vue/pin-input";
import type { InputOTPContextProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<InputOTPContextProps>();
const props = useAttrs() as Omit<InputOTPContextProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <PinInput.Context v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </PinInput.Context>
</template>
