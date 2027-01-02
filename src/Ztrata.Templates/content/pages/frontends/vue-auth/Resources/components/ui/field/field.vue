<script setup lang="ts">
import { useAttrs } from "vue";
import { Field as FieldPrimitive } from "@wirekyt/vue/field";
import { cn } from "cn";
import { fieldVariants } from "./variants";
import type { FieldProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, orientation = "vertical" } = defineProps<FieldProps>();
const props = useAttrs() as Omit<
  FieldProps,
  "class" | "orientation" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <FieldPrimitive.Root
    data-slot="field"
    :data-orientation="orientation"
    v-bind="props"
    :class="cn(fieldVariants({ orientation }), className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </FieldPrimitive.Root>
</template>
