<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import type { DialogProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<DialogProps>();
const props = useAttrs() as Omit<DialogProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <DialogPrimitive.Root :lazyMount="true" :unmountOnExit="true" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.Root>
</template>
