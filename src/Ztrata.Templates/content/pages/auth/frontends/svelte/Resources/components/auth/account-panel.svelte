<script lang="ts">
  import type { Snippet } from 'svelte';

  let { title, description, children }: { title: string; description?: string; children: Snippet } = $props();
  const titleId = $props.id();
</script>

<section aria-labelledby={titleId} class="rounded-3xl bg-muted p-1">
  <header class="px-3 py-2">
    <h2 id={titleId} class="text-sm font-semibold">{title}</h2>
    {#if description}<p class="text-sm text-muted-foreground">{description}</p>{/if}
  </header>
  <div class="space-y-4 rounded-2xl border border-border bg-card p-4 text-card-foreground">
    {@render children()}
  </div>
</section>
