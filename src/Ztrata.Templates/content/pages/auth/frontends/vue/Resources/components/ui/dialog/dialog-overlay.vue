<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import { cn } from "cn";
import type { DialogOverlayProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<DialogOverlayProps>();
const props = useAttrs() as Omit<
  DialogOverlayProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <DialogPrimitive.Backdrop
    data-slot="dialog-overlay"
    v-bind="props"
    :class="cn('fixed inset-0 isolate z-50 bg-black/30 duration-100 supports-backdrop-filter:backdrop-blur-sm data-open:animate-in data-open:fade-in-0 data-closed:animate-out data-closed:fade-out-0', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.Backdrop>
</template>
