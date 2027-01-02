<script setup lang="ts">
import { computed } from 'vue';
import { Form, Head, Link, usePage } from '@inertiajs/vue3';
import { Button, buttonVariants } from '@/components/ui/button';

defineProps<{ title: string }>();
const page = usePage<{ auth: { user: { name: string } | null } }>();
const currentPath = computed(() => page.url.split('?')[0]);
const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
const links = [
  { label: 'General', href: '/settings/general' },
  { label: 'Security', href: '/settings/security' },
];
</script>

<template>
  <Head :title="title" />
  <header class="border-b border-border bg-background">
    <div class="mx-auto flex max-w-4xl flex-wrap items-center justify-between gap-3 px-6 py-3">
      <Link href="/" class="font-semibold">{{ appName }}</Link>
      <div class="flex items-center gap-4">
        <span v-if="page.props.auth.user" class="text-sm text-muted-foreground">{{ page.props.auth.user.name }}</span>
        <Form v-slot="{ processing }" action="/logout" method="post">
          <Button type="submit" variant="outline" :disabled="processing">Log out</Button>
        </Form>
      </div>
    </div>
  </header>
  <main class="mx-auto max-w-4xl px-6 py-8">
    <h1 class="mb-6 text-2xl font-semibold">Account settings</h1>
    <div class="grid gap-6 md:grid-cols-[10rem_minmax(0,1fr)]">
      <nav aria-label="Account settings" class="flex gap-1 md:flex-col">
        <Link
          v-for="{ label, href } in links"
          :key="href"
          :href="href"
          :aria-current="currentPath === href ? 'page' : undefined"
          :class="buttonVariants({ variant: currentPath === href ? 'secondary' : 'ghost', class: 'justify-start' })"
        >
          {{ label }}
        </Link>
      </nav>
      <div class="space-y-5"><slot /></div>
    </div>
  </main>
</template>
