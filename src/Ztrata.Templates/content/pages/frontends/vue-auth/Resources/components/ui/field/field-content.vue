<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { FieldContentProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldContentProps>();
const props = useAttrs() as Omit<FieldContentProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <wire.div data-slot="field-content" :class="cn('flex flex-1 flex-col gap-1 leading-5', className)" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
