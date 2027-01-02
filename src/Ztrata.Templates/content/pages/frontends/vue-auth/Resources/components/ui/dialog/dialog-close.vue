<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import type { DialogCloseProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<DialogCloseProps>();
const props = useAttrs() as Omit<DialogCloseProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <DialogPrimitive.CloseTrigger data-slot="dialog-close" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.CloseTrigger>
</template>
