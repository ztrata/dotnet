<script setup lang="ts">
import { mergeProps, useAttrs } from "vue";
import { useForwardExpose, wire } from "@wirekyt/vue";

import { useFieldContext, type FieldLabelProps } from "@wirekyt/vue/field";
import { cn } from "cn";
import type { LabelProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<LabelProps>();
const props = useAttrs() as Omit<
  FieldLabelProps,
  "class" | "children" | "ref" | "key" | "modelValue" | "onUpdate:modelValue"
>;

const field = useFieldContext();
const { forwardRef } = useForwardExpose();
</script>

<template>
  <wire.label
    data-slot="label"
    v-bind="mergeProps({ ...field?.getLabelProps() }, props)"
    :ref="forwardRef"
    :class="cn('[[data-slot=field]:has(:disabled,_[data-disabled])_&]:pointer-events-none [[data-slot=field]:has(:disabled,_[data-disabled])_&]:opacity-50 flex items-center gap-2 text-sm leading-none font-medium select-none group-data-[disabled=true]:pointer-events-none group-data-[disabled=true]:opacity-50 group-data-disabled/field:pointer-events-none group-data-disabled/field:opacity-50 peer-disabled:cursor-not-allowed peer-disabled:opacity-50 peer-data-disabled:cursor-not-allowed peer-data-disabled:opacity-50', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.label>
</template>
