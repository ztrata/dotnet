<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { PinInput } from "@wirekyt/vue/pin-input";
import { cn } from "cn";
import type { InputOTPLabelProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<InputOTPLabelProps>();
const props = useAttrs() as Omit<
  InputOTPLabelProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <PinInput.Label
    :ref="forwardRef"
    data-slot="input-otp-label"
    :class="cn('', className)"
    v-bind="props"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </PinInput.Label>
</template>
