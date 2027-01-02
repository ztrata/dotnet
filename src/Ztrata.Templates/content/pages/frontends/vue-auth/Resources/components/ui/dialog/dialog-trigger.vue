<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import type { DialogTriggerProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<DialogTriggerProps>();
const props = useAttrs() as Omit<DialogTriggerProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <DialogPrimitive.Trigger data-slot="dialog-trigger" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.Trigger>
</template>
