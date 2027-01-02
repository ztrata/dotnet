<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { FieldTitleProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldTitleProps>();
const props = useAttrs() as Omit<FieldTitleProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <wire.div data-slot="field-label" :class="cn('flex w-fit items-center gap-2 text-sm font-medium [[data-slot=field][data-disabled=true]_&]:opacity-50', className)" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
