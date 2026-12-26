<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroTitleProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroTitleProps>();
</script>

<template>
  <wire.h1 data-slot="hero-title" v-bind="$attrs" :class="cn(`font-heading text-3xl font-medium text-balance tracking-tight md:text-4xl lg:text-6xl [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_[data-slot='hero-header']:has(>_[data-slot='hero-body'])_>_:not(&,_[data-slot='hero-body'])]:lg:col-span-full`, className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.h1>
</template>
