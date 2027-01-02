<script setup lang="ts">
import { Head, Link } from '@inertiajs/vue3';
import bg from '@/assets/bg.webp';
import dotnet from '@/assets/dotnet.svg';
import inertia from '@/assets/inertia.svg';
import vue from '@/assets/vue.svg';
import ztrata from '@/assets/ztrata.svg';
import { Hero, HeroBackground, HeroHeader, HeroTitle } from '@/components/sections/hero';
import { buttonVariants } from '@/components/ui/button';

defineProps<{ signedIn: boolean }>();
const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
const technologies = [
  { name: '.NET', src: dotnet },
  { name: 'Ztrata', src: ztrata, invert: true },
  { name: 'Vue', src: vue },
  { name: 'Inertia', src: inertia },
];
</script>

<template>
  <Head title="Welcome" />
  <main class="relative">
    <nav aria-label="Account" class="absolute inset-x-0 top-0 z-10 flex justify-end gap-2 p-4 sm:p-6">
      <Link v-if="signedIn" href="/settings/general" :class="buttonVariants()">Settings</Link>
      <template v-else>
        <Link href="/register" :class="buttonVariants()">Register</Link>
        <Link href="/login" :class="buttonVariants({ variant: 'outline' })">Log in</Link>
      </template>
    </nav>
    <Hero class="flex min-h-svh flex-col justify-center">
      <HeroBackground>
        <img :src="bg" alt="" width="1280" height="853" class="absolute bottom-0 h-[60%] w-full object-cover object-bottom dark:hidden" />
        <div class="absolute inset-0 bg-linear-to-b from-background via-background via-45% to-transparent"></div>
      </HeroBackground>
      <HeroHeader class="max-w-sm!">
        <HeroTitle class="text-3xl!">{{ appName }}</HeroTitle>
        <div class="mt-4 flex flex-col items-center gap-3">
          <p class="text-sm text-muted-foreground">Built with</p>
          <ul class="flex items-center justify-center gap-6">
            <li v-for="{ name, src, invert } in technologies" :key="name">
              <img :src="src" :alt="name" class="h-7 w-auto" :class="{ 'dark:invert': invert }" />
            </li>
          </ul>
        </div>
      </HeroHeader>
    </Hero>
  </main>
</template>
