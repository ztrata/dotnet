<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { SeparatorProps } from "./types";

defineOptions({ inheritAttrs: false });

const {
  class: className,
  orientation = "horizontal",
  decorative = true,
} = defineProps<SeparatorProps>();
const props = useAttrs() as Omit<
  SeparatorProps,
  "class" | "orientation" | "decorative" | "modelValue" | "onUpdate:modelValue"
>;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <wire.div
    :ref="forwardRef"
    data-slot="separator"
    :role="decorative ? 'none' : 'separator'"
    :aria-orientation="decorative ? undefined : orientation"
    :data-orientation="orientation"
    :class="
      cn(
        'bg-border shrink-0',
        orientation === 'vertical' ? '-mx-[0.5px] w-px self-stretch' : '-my-[0.5px] h-px w-full',
        className,
      )
    "
    v-bind="props"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
