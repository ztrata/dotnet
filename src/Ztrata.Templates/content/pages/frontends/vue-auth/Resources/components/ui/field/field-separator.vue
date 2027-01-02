<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import { Separator } from "@/components/ui/separator";
import type { FieldSeparatorProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<FieldSeparatorProps>();
const props = useAttrs() as Omit<
  FieldSeparatorProps,
  "class" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <wire.div
    data-slot="field-separator"
    :data-content="Boolean($slots.default)"
    :class="cn('relative h-5 text-sm [[data-slot=field-group][data-variant=outline]_&]:-mb-2', className)"
    v-bind="props"
  >
    <template v-if="$slots.render" #render="scope">
      <slot name="render" v-bind="scope" />
    </template>
    <template #default>
      <Separator class="absolute inset-0 top-1/2" />
      <template v-if="$slots.default">
        <wire.span class="relative mx-auto block w-fit bg-background px-2 text-muted-foreground empty:hidden" data-slot="field-separator-content">
          <slot />
        </wire.span>
      </template>
    </template>
  </wire.div>
</template>
