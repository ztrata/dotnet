<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroMediaProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroMediaProps>();
</script>

<template>
  <wire.div data-slot="hero-media" v-bind="$attrs" :class="cn(`relative min-w-0 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']_>_&]:lg:col-start-2 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']_>_&]:lg:row-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media']):has(>_[data-slot='hero-footer'])_>_&]:lg:row-span-2`, className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
