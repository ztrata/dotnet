<script setup lang="ts">
import { wire } from "@wirekyt/vue";
import { cn } from "cn";
import type { HeroDescriptionProps } from "./types";

defineOptions({ inheritAttrs: false });

const { class: className } = defineProps<HeroDescriptionProps>();
</script>

<template>
  <wire.p
    data-slot="hero-description"
    v-bind="$attrs"
    :class="cn(`max-w-prose text-sm text-pretty text-muted-foreground md:text-base`, className)"
  >
    <template v-for="(_, name) in $slots" #[name]="scope">
      <slot :name="name" v-bind="scope ?? {}" />
    </template>
  </wire.p>
</template>
