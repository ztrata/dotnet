<script setup lang="ts">
import { useAttrs } from "vue";
import { Fieldset as FieldsetPrimitive } from "@wirekyt/vue/fieldset";
import { cn } from "cn";
import type { FieldLegendProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, variant = "legend" } = defineProps<FieldLegendProps>();
const props = useAttrs() as Omit<
  FieldLegendProps,
  "class" | "variant" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <FieldsetPrimitive.Legend
    data-slot="field-legend"
    :data-variant="variant"
    :class="cn('mb-5 font-medium data-[variant=label]:text-sm data-[variant=legend]:text-base', className)"
    v-bind="props"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </FieldsetPrimitive.Legend>
</template>
