<script setup lang="ts">
import { useAttrs } from "vue";
import { wire } from "@wirekyt/vue";
import { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import { cn } from "cn";

import { Button } from "@/components/ui/button";
import type { DialogFooterProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, showCloseButton = false } = defineProps<DialogFooterProps>();
const props = useAttrs() as Omit<
  DialogFooterProps,
  "class" | "showCloseButton" | "modelValue" | "onUpdate:modelValue"
>;
</script>

<template>
  <wire.div data-slot="dialog-footer" :class="cn('flex flex-col-reverse gap-2 sm:flex-row sm:justify-end', className)" v-bind="props">
    <template v-if="$slots.render" #render="scope">
      <slot name="render" v-bind="scope" />
    </template>
    <template #default>
      <slot />
      <template v-if="showCloseButton">
        <DialogPrimitive.CloseTrigger>
          <template #render="{ props: renderProps }">
            <Button v-bind="renderProps" variant="outline">Close</Button>
          </template>
        </DialogPrimitive.CloseTrigger>
      </template>
    </template>
  </wire.div>
</template>
