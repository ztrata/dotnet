<script setup lang="ts">
import { useAttrs } from "vue";
import { useForwardExpose } from "@wirekyt/vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import { buttonVariants } from "./variants";
import type { ButtonProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, variant = "default", size = "default" } = defineProps<ButtonProps>();
const props = useAttrs() as Omit<
  ButtonProps,
  "class" | "variant" | "size" | "modelValue" | "onUpdate:modelValue"
>;

const { forwardRef } = useForwardExpose();
</script>

<template>
  <wire.button
    :ref="forwardRef"
    data-slot="button"
    :data-variant="variant"
    :data-size="size"
    v-bind="props"
    :class="cn(buttonVariants({ className, size, variant }))"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.button>
</template>
