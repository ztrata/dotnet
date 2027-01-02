<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import { cn } from "cn";
import type { DialogTitleProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<DialogTitleProps>();
const props = useAttrs() as Omit<DialogTitleProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <DialogPrimitive.Title
    data-slot="dialog-title"
    v-bind="props"
    :class="cn('font-heading text-base leading-none font-medium', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.Title>
</template>
