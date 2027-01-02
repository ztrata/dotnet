<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { PinInput } from "@wirekyt/vue/pin-input";
import { cn } from "cn";
import type { InputOTPProps, RootProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<InputOTPProps>();
const value = defineModel<RootProps["modelValue"]>("value");
const props = useAttrs() as Omit<InputOTPProps, "class">;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <PinInput.Root
    :ref="forwardRef"
    v-model="value"
    data-slot="input-otp"
    :class="cn('disabled:cursor-not-allowed', className)"
    v-bind="props"
  >
    <template v-if="$slots.render" #render="scope">
      <slot name="render" v-bind="scope" />
    </template>
    <template #default>
      <PinInput.Control data-slot="input-otp-control" class="flex items-center gap-2 has-disabled:opacity-50">
        <slot />
      </PinInput.Control>
      <PinInput.HiddenInput />
    </template>
  </PinInput.Root>
</template>
