<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import type { DialogContextProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<DialogContextProps>();
const props = useAttrs() as Omit<DialogContextProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <DialogPrimitive.Context v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.Context>
</template>
