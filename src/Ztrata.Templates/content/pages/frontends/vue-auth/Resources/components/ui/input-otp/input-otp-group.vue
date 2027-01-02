<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { InputOTPGroupProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<InputOTPGroupProps>();
const props = useAttrs() as Omit<
  InputOTPGroupProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <wire.div
    :ref="forwardRef"
    data-slot="input-otp-group"
    :class="cn('flex items-center rounded-lg outline-1 -outline-offset-1 outline-field-border outline-solid has-aria-invalid:ring-2 has-aria-invalid:ring-destructive/20 has-aria-invalid:outline-destructive dark:has-aria-invalid:ring-destructive/40 dark:has-aria-invalid:outline-destructive/50', className)"
    v-bind="props"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
