<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { PinInput } from "@wirekyt/vue/pin-input";
import { cn } from "cn";
import type { InputOTPSlotProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, index } = defineProps<InputOTPSlotProps>();
const props = useAttrs();

const { forwardRef } = useForwardExpose();
</script>

<template>
  <PinInput.Input
    :ref="forwardRef"
    :index="index"
    data-slot="input-otp-slot"
    :class="cn('relative flex size-8 items-center justify-center border-field-border bg-field text-center text-xs outline-1 -outline-offset-1 outline-transparent transition-[color,box-shadow,outline-color] duration-200 outline-solid first:rounded-l-lg last:rounded-r-lg data-[active=true]:z-10 data-[active=true]:ring-2 data-[active=true]:ring-ring/30 data-[active=true]:outline-ring data-[active=true]:aria-invalid:ring-destructive/20 data-[active=true]:aria-invalid:outline-destructive dark:data-[active=true]:aria-invalid:ring-destructive/40 dark:data-[active=true]:aria-invalid:outline-destructive/50 [&:not(:last-child)]:border-r', className)"
    v-bind="props"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </PinInput.Input>
</template>
