<script setup lang="ts">
import { Head } from '@inertiajs/vue3'

defineProps<{ message: string }>()
</script>

<template>
  <Head title="ZtrataApp" />
  <main>
    <h1>{{ message }}</h1>
    <p>Edit <code>Resources/pages/home.vue</code> to change this page.</p>
  </main>
</template>

<style scoped>
main {
  font-family: system-ui, sans-serif;
  margin: 20vh auto;
  text-align: center;
}
</style>
