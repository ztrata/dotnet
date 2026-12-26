<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroHeaderProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroHeaderProps>();
</script>

<template>
  <wire.header data-slot="hero-header" v-bind="$attrs" :class="cn(`flex min-w-0 flex-col w-full max-w-5xl gap-4 [align-items:var(--hero-align)] [text-align:var(--hero-align)] [justify-self:var(--hero-align)] [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_:not(&,_[data-slot='hero-media'],_[data-slot='hero-footer'],_[data-slot='hero-background'])]:lg:col-span-full [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:col-start-1 [[data-slot='hero'][data-layout='split']_>_[data-slot='hero-container']:has(>_[data-slot='hero-media'])_>_&]:lg:row-start-1 [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:grid [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:max-w-none [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:items-center [[data-slot='hero'][data-layout='split-header']_>_[data-slot='hero-container']_>_&:has(>_[data-slot='hero-body'])]:lg:gap-x-16`, className)">
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.header>
</template>
