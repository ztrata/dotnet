<script setup lang="ts">
import { useAttrs } from "vue";
import { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import { cn } from "cn";
import type { CheckboxRootBaseProps, CheckboxRootProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<CheckboxRootProps>();
const checked = defineModel<CheckboxRootBaseProps["checked"]>("checked");
const props = useAttrs() as Omit<CheckboxRootProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <CheckboxPrimitive.Root
    data-slot="checkbox"
    v-model:checked="checked"
    v-bind="props"
    :class="cn('inline-flex items-center gap-2 data-[disabled]:opacity-50', className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </CheckboxPrimitive.Root>
</template>
