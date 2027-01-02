<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { FieldGroupProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldGroupProps>();
const props = useAttrs() as Omit<FieldGroupProps, "class" | "modelValue" | "onUpdate:modelValue">;
</script>

<template>
  <wire.div data-slot="field-group" :class="cn('flex w-full flex-col gap-5 data-[slot=checkbox-group]:gap-3 *:data-[slot=field-group]:gap-4', className)" v-bind="props">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
