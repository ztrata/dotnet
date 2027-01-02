<script setup lang="ts">
import { useAttrs } from "vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import type { DialogRootProviderProps } from "./types";

defineOptions({ inheritAttrs: false });

defineProps<DialogRootProviderProps>();
const props = useAttrs() as Omit<DialogRootProviderProps, "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <DialogPrimitive.RootProvider v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </DialogPrimitive.RootProvider>
</template>
