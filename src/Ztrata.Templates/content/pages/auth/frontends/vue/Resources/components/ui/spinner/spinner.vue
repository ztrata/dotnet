<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { Loader2Icon } from "@lucide/vue";
import { cn } from "cn";
import type { SpinnerProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, variant = "default" } = defineProps<SpinnerProps>();
const props = useAttrs() as Omit<
  SpinnerProps,
  "class" | "variant" | "modelValue" | "onUpdate:modelValue"
>;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <template v-if="variant === 'gradient'">
    <svg
      data-slot="spinner"
      data-variant="gradient"
      role="status"
      aria-label="Loading"
      viewBox="0 0 24 24"
      :class="cn('size-4 animate-spin shrink-0 rounded-full', className)"
      v-bind="props"
      :ref="forwardRef"
    >
      <slot />
    </svg>
  </template>
  <template v-else>
    <Loader2Icon
      data-slot="spinner"
      role="status"
      aria-label="Loading"
      :class="cn('size-4 animate-spin ', className)"
      v-bind="props"
      :ref="forwardRef"
    >
      <template v-if="$slots.default" #default="scope">
        <slot name="default" v-bind="scope" />
      </template>
    </Loader2Icon>
  </template>
</template>
