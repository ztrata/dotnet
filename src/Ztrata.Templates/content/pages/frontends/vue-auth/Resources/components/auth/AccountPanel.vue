<script setup lang="ts">
import { useId } from 'vue';

defineProps<{ title: string; description?: string }>();
const titleId = useId();
</script>

<template>
  <section :aria-labelledby="titleId" class="rounded-3xl bg-muted p-1">
    <header class="px-3 py-2">
      <h2 :id="titleId" class="text-sm font-semibold">{{ title }}</h2>
      <p v-if="description" class="text-sm text-muted-foreground">{{ description }}</p>
    </header>
    <div class="space-y-4 rounded-2xl border border-border bg-card p-4 text-card-foreground">
      <slot />
    </div>
  </section>
</template>
