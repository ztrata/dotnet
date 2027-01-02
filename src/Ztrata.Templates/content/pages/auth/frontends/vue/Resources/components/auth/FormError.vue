<script setup lang="ts">
defineProps<{ error?: string }>();
</script>

<template>
  <p v-if="error" role="alert" class="text-sm text-destructive-foreground">{{ error }}</p>
</template>
