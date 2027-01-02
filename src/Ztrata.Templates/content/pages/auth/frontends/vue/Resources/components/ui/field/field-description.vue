<script setup lang="ts">
import { mergeProps, useAttrs } from "vue";
import { wire } from "@wirekyt/vue";

import { useFieldContext } from "@wirekyt/vue/field";
import { cn } from "cn";
import type { FieldDescriptionProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldDescriptionProps>();
const field = useFieldContext();
const props = useAttrs() as Omit<
  FieldDescriptionProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <wire.p
    v-bind="mergeProps({ ...field?.getHelperTextProps() }, props)"
    data-slot="field-description"
    :class="cn('text-start text-sm leading-5 font-normal text-muted-foreground [[data-variant=label]+&]:-mt-4 [[data-variant=legend]+&]:-mt-3.5 last:mt-0 nth-last-2:-mt-1 [&>a]:underline [&>a]:underline-offset-4 [&>a:hover]:text-primary [[data-slot=field][data-orientation=horizontal]_&]:text-balance [[data-slot=field]:has([data-horizontal])_&]:text-balance', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.p>
</template>
