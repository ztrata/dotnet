<script lang="ts">
  import { Form, Link, usePage } from '@inertiajs/svelte';
  import type { Snippet } from 'svelte';
  import { Button, buttonVariants } from '@/components/ui/button';

  let { title, children }: { title: string; children: Snippet } = $props();
  const page = usePage<{ auth: { user: { name: string } | null } }>();
  const currentPath = $derived(page.url.split('?')[0]);
  const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
  const links = [
    { label: 'General', href: '/settings/general' },
    { label: 'Security', href: '/settings/security' },
  ];
</script>

<svelte:head><title>{title} - {appName}</title></svelte:head>

<header class="border-b border-border bg-background">
  <div class="mx-auto flex max-w-4xl flex-wrap items-center justify-between gap-3 px-6 py-3">
    <Link href="/" class="font-semibold">{appName}</Link>
    <div class="flex items-center gap-4">
      {#if page.props.auth.user}<span class="text-sm text-muted-foreground">{page.props.auth.user.name}</span>{/if}
      <Form action="/logout" method="post">
        {#snippet children({ processing })}
          <Button type="submit" variant="outline" disabled={processing}>Log out</Button>
        {/snippet}
      </Form>
    </div>
  </div>
</header>

<main class="mx-auto max-w-4xl px-6 py-8">
  <h1 class="mb-6 text-2xl font-semibold">Account settings</h1>
  <div class="grid gap-6 md:grid-cols-[10rem_minmax(0,1fr)]">
    <nav aria-label="Account settings" class="flex gap-1 md:flex-col">
      {#each links as { label, href } (href)}
        <Link {href} aria-current={currentPath === href ? 'page' : undefined} class={buttonVariants({ variant: currentPath === href ? 'secondary' : 'ghost', class: 'justify-start' })}>
          {label}
        </Link>
      {/each}
    </nav>
    <div class="space-y-5">{@render children()}</div>
  </div>
</main>
