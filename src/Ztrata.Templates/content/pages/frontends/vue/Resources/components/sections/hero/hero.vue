<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className, layout = "stacked", align } = defineProps<HeroProps>();
</script>

<template>
  <wire.section
    data-slot="hero"
    :data-layout="layout"
    :data-align="align"
    v-bind="$attrs"
    :class="cn(`relative isolate px-6 py-16 [--hero-align:center] md:px-12 lg:py-24 [&[data-layout='split-header']:not([data-align])]:[--hero-align:start] [&[data-align='start']]:[--hero-align:start] [&[data-layout='split']:not([data-align])]:lg:[--hero-align:start]`, className)"
  >
    <div data-slot="hero-container" class="mx-auto grid w-full max-w-6xl grid-cols-1 gap-10 md:gap-12 lg:gap-16 [[data-slot='hero'][data-layout='split']_>_&:has(>_[data-slot='hero-media'])]:lg:grid-cols-2 [[data-slot='hero'][data-layout='split']_>_&:has(>_[data-slot='hero-media'])]:lg:items-center">
      <slot />
    </div>
  </wire.section>
</template>
