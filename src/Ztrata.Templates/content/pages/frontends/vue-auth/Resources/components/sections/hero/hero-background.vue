<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroBackgroundProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroBackgroundProps>();
</script>

<template>
  <wire.div
    data-slot="hero-background"
    v-bind="$attrs"
    :class="cn('pointer-events-none absolute inset-0 -z-10 overflow-clip', className)"
    aria-hidden="true"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.div>
</template>
