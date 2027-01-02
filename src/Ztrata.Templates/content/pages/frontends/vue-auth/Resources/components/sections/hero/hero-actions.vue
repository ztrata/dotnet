<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroActionsProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroActionsProps>();
</script>

<template>
  <wire.div data-slot="hero-actions" v-bind="$attrs" :class="cn('mt-2 flex w-full flex-wrap items-center gap-3 [justify-content:var(--hero-align)]', className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
