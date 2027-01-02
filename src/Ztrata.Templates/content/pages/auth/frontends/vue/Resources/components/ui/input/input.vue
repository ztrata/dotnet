<script setup lang="ts">
import { useAttrs } from "vue";
import { Field } from "@wirekyt/vue/field";
import { cn } from "cn";
import { inputVariants } from "./variants";
import type { InputProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, type, "data-size": dataSize = "default" } = defineProps<InputProps>();
const props = useAttrs();
</script>

<template>
  <Field.Input
    :type="type"
    data-slot="input"
    :data-size="dataSize"
    :class="cn(inputVariants({ size: dataSize }), className)"
    v-bind="props"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </Field.Input>
</template>
