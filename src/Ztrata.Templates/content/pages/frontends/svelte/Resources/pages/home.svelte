<script lang="ts">
  import { Hero, HeroBackground, HeroDescription, HeroHeader, HeroTitle } from '@/components/sections/hero'
  import dotnet from '@/assets/dotnet.svg'
  import inertia from '@/assets/inertia.svg'
  import svelte from '@/assets/svelte.svg'
  import ztrata from '@/assets/ztrata.svg'
  import bg from '@/assets/bg.webp'

  let { message }: { message: string } = $props()

  const technologies = [
    { name: '.NET', src: dotnet },
    { name: 'Ztrata', src: ztrata },
    { name: 'Svelte', src: svelte },
    { name: 'Inertia', src: inertia },
  ]
</script>

<svelte:head>
  <title>{message}</title>
</svelte:head>

<Hero class="flex min-h-svh flex-col justify-center">
  <HeroBackground>
    <img
      src={bg}
      alt=""
      width={1280}
      height={853}
      class="absolute bottom-0 h-[60%] w-full object-cover object-bottom dark:hidden"
    />
    <div class="absolute inset-0 bg-linear-to-b from-background via-background via-45% to-transparent"></div>
  </HeroBackground>
  <HeroHeader class="max-w-sm!">
    <HeroTitle class="text-3xl!">{message}</HeroTitle>
    <HeroDescription>Build reactive apps with full-stack page routing and UI using Svelte and Inertia</HeroDescription>
    <div class="mt-4 flex flex-col items-center gap-3">
      <p class="text-sm text-muted-foreground">Built with</p>
      <ul class="flex items-center justify-center gap-6">
        {#each technologies as technology (technology.name)}
          <li>
            <img
              src={technology.src}
              alt={technology.name}
              class="pointer-events-none h-7 w-auto select-none"
            />
          </li>
        {/each}
      </ul>
    </div>
  </HeroHeader>
</Hero>
