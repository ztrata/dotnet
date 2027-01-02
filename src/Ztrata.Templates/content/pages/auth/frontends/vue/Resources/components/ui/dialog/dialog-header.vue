<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { DialogHeaderProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<DialogHeaderProps>();
const props = useAttrs() as Omit<DialogHeaderProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <wire.div data-slot="dialog-header" :class="cn('flex flex-col gap-1.5', className)" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
