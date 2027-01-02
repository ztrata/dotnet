<script setup lang="ts">
import { useAttrs } from "vue";
import { Label } from "@/components/ui/label";
import { cn } from "cn";
import type { FieldLabelProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldLabelProps>();
const props = useAttrs() as Omit<FieldLabelProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <Label data-slot="field-label" v-bind="props" :class="cn('flex w-fit gap-2 leading-5 has-data-checked:bg-fill-subtle has-[>[data-slot=field]]:w-full has-[>[data-slot=field]]:flex-col has-[>[data-slot=field]]:rounded-2xl has-[>[data-slot=field]]:border has-[>[data-slot=field]]:not-has-[:disabled,[data-disabled]]:hover:bg-fill-subtle has-[>[data-slot=field]]:has-[:focus-visible]:border-ring has-[>[data-slot=field]]:has-[:focus-visible]:ring-3 has-[>[data-slot=field]]:has-[:focus-visible]:ring-ring/30 *:data-[slot=field]:p-3.75 [[data-slot=field][data-disabled=true]_&]:opacity-50', className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </Label>
</template>
