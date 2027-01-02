<script setup lang="ts">
import { Head, Link } from '@inertiajs/vue3';

defineProps<{ title: string; description?: string }>();
const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
</script>

<template>
  <Head :title="title" />
  <main class="grid min-h-svh place-items-center p-6">
    <div class="w-full max-w-sm space-y-6">
      <Link href="/" class="block text-center text-sm font-semibold">{{ appName }}</Link>
      <header class="space-y-1 text-center">
        <h1 class="text-2xl font-semibold tracking-tight">{{ title }}</h1>
        <p v-if="description" class="text-sm text-muted-foreground">{{ description }}</p>
      </header>
      <slot />
    </div>
  </main>
</template>
