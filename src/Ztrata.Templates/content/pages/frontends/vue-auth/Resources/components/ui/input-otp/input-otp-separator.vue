<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { MinusIcon } from "@lucide/vue";
import { wire } from "@wirekyt/vue";
import type { InputOTPSeparatorProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<InputOTPSeparatorProps>();
const props = useAttrs() as Omit<InputOTPSeparatorProps, "modelValue" | "onUpdate:modelValue">;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <wire.div
    :ref="forwardRef"
    data-slot="input-otp-separator"
    class="flex items-center [&_svg:not([class*=size-])]:size-4"
    role="separator"
    v-bind="props"
  >
    <template v-if="$slots.render" #render="scope">
      <slot name="render" v-bind="scope" />
    </template>
    <template #default><MinusIcon /></template>
  </wire.div>
</template>
