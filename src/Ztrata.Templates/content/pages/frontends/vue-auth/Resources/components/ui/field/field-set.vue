<script setup lang="ts">
import { useAttrs } from "vue";
import { Fieldset as FieldsetPrimitive } from "@wirekyt/vue/fieldset";
import { cn } from "cn";
import type { FieldSetProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldSetProps>();
const props = useAttrs() as Omit<FieldSetProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <FieldsetPrimitive.Root
    data-slot="field-set"
    v-bind="props"
    :class="cn('flex flex-col gap-5', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </FieldsetPrimitive.Root>
</template>
