<script lang="ts">
  import { Link } from '@inertiajs/svelte';
  import type { Snippet } from 'svelte';

  let { title, description, children }: { title: string; description?: string; children: Snippet } = $props();
  const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
</script>

<svelte:head><title>{title} - {appName}</title></svelte:head>

<main class="grid min-h-svh place-items-center p-6">
  <div class="w-full max-w-sm space-y-6">
    <Link href="/" class="block text-center text-sm font-semibold">{appName}</Link>
    <header class="space-y-1 text-center">
      <h1 class="text-2xl font-semibold tracking-tight">{title}</h1>
      {#if description}<p class="text-sm text-muted-foreground">{description}</p>{/if}
    </header>
    {@render children()}
  </div>
</main>
