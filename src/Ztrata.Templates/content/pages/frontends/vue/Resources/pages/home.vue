<script setup lang="ts">
import { Hero, HeroBackground, HeroDescription, HeroHeader, HeroTitle } from '@/components/sections/hero'
import dotnet from '@/assets/dotnet.svg'
import inertia from '@/assets/inertia.svg'
import vue from '@/assets/vue.svg'
import ztrata from '@/assets/ztrata.svg'
import bg from '@/assets/bg.webp'
import { Head } from '@inertiajs/vue3'

defineProps<{ message: string }>()

const technologies = [
  { name: '.NET', src: dotnet },
  { name: 'Ztrata', src: ztrata },
  { name: 'Vue', src: vue },
  { name: 'Inertia', src: inertia },
]
</script>

<template>
  <Head :title="message" />
  <Hero class="flex min-h-svh flex-col justify-center">
    <HeroBackground>
      <img
        :src="bg"
        alt=""
        width="1280"
        height="853"
        class="absolute bottom-0 h-[60%] w-full object-cover object-bottom dark:hidden"
      />
      <div class="absolute inset-0 bg-linear-to-b from-background via-background via-45% to-transparent" />
    </HeroBackground>
    <HeroHeader class="max-w-sm!">
      <HeroTitle class="text-3xl!">{{ message }}</HeroTitle>
      <HeroDescription>Build reactive apps with full-stack page routing and UI using Vue and Inertia</HeroDescription>
      <div class="mt-4 flex flex-col items-center gap-3">
        <p class="text-sm text-muted-foreground">Built with</p>
        <ul class="flex items-center justify-center gap-6">
          <li v-for="technology in technologies" :key="technology.name">
            <img
              :src="technology.src"
              :alt="technology.name"
              class="pointer-events-none h-7 w-auto select-none"
            />
          </li>
        </ul>
      </div>
    </HeroHeader>
  </Hero>
</template>
