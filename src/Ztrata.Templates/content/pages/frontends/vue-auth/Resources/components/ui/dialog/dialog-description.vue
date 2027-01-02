<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import { cn } from "cn";
import type { DialogDescriptionProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<DialogDescriptionProps>();
const props = useAttrs() as Omit<
  DialogDescriptionProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <DialogPrimitive.Description
    data-slot="dialog-description"
    v-bind="props"
    :class="cn('text-sm text-muted-foreground *:[a]:underline *:[a]:underline-offset-3 *:[a]:hover:text-foreground', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.Description>
</template>
