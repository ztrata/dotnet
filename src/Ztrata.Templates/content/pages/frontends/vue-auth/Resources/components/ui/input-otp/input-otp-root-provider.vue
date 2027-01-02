<script setup lang="ts">
import { useAttrs } from "vue";
import { PinInput } from "@wirekyt/vue/pin-input";
import type { InputOTPRootProviderProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<InputOTPRootProviderProps>();
const props = useAttrs() as Omit<InputOTPRootProviderProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <PinInput.RootProvider v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </PinInput.RootProvider>
</template>
