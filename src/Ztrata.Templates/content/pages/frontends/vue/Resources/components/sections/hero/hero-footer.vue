<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroFooterProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroFooterProps>();
</script>

<template>
  <wire.footer data-slot="hero-footer" v-bind="$attrs" :class="cn(`flex min-w-0 flex-col gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)] [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:col-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:row-start-2`, className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.footer>
</template>
