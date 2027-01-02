<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroBodyProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroBodyProps>();
</script>

<template>
  <wire.div data-slot="hero-body" v-bind="$attrs" :class="cn('flex min-w-0 flex-col gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)]', className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
