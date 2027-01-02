<script setup lang="ts">
import { computed, useAttrs } from "vue";
import { Fieldset as FieldsetPrimitive } from "@wirekyt/vue/fieldset";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { FieldSetErrorProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, errors } = defineProps<FieldSetErrorProps>();
const props = useAttrs() as Omit<
  FieldSetErrorProps,
  "class" | "errors" | "modelValue" | "onUpdate:modelValue"
>;

const uniqueErrors = computed(() =>
  errors ? [...new Map(errors.map((error) => [error?.message, error])).values()] : [],
);
</script>

<template>
  <template v-if="$slots.default || uniqueErrors.length > 1 || uniqueErrors[0]?.message">
    <FieldsetPrimitive.ErrorText
      data-slot="fieldset-error"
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
    </FieldsetPrimitive.ErrorText>
  </template>
</template>
