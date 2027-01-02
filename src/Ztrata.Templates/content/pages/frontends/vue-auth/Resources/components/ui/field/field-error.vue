<script setup lang="ts">
import { computed, useAttrs } from "vue";
import { Field as FieldPrimitive } from "@wirekyt/vue/field";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { FieldErrorProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, errors } = defineProps<FieldErrorProps>();
const props = useAttrs() as Omit<
  FieldErrorProps,
  "class" | "errors" | "modelValue" | "onUpdate:modelValue"
>;

const uniqueErrors = computed(() =>
  errors ? [...new Map(errors.map((error) => [error?.message, error])).values()] : [],
);
</script>

<template>
  <template v-if="$slots.default || uniqueErrors.length > 1 || uniqueErrors[0]?.message">
    <FieldPrimitive.ErrorText
      data-slot="field-error"
      :class="cn('text-sm leading-5 font-normal text-destructive-foreground [[data-variant=label]+&]:-mt-4 [[data-variant=legend]+&]:-mt-3.5', className)"
      v-bind="props"
    >
      <template #default>
        <template v-if="$slots.default"><slot /></template>
        <template v-else-if="uniqueErrors.length === 1">{{ uniqueErrors[0]?.message }}</template>
        <template v-else>
          <wire.ul class="ml-4 flex list-disc flex-col gap-1">
            <template v-for="(error, index) in uniqueErrors" :key="index">
              <template v-if="error?.message">
                <wire.li>{{ error.message }}</wire.li>
              </template>
            </template>
          </wire.ul>
        </template>
      </template>
    </FieldPrimitive.ErrorText>
  </template>
</template>
