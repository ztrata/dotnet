<script lang="ts">
  import { Link } from '@inertiajs/svelte';
  import bg from '@/assets/bg.webp';
  import dotnet from '@/assets/dotnet.svg';
  import inertia from '@/assets/inertia.svg';
  import svelte from '@/assets/svelte.svg';
  import ztrata from '@/assets/ztrata.svg';
  import { Hero, HeroBackground, HeroHeader, HeroTitle } from '@/components/sections/hero';
  import { buttonVariants } from '@/components/ui/button';

  let { signedIn }: { signedIn: boolean } = $props();
  const appName = import.meta.env.VITE_APP_NAME || 'ZtrataApp';
  const technologies = [
    { name: '.NET', src: dotnet },
    { name: 'Ztrata', src: ztrata, invert: true },
    { name: 'Svelte', src: svelte },
    { name: 'Inertia', src: inertia },
  ];
</script>

<svelte:head><title>Welcome - {appName}</title></svelte:head>

<main class="relative">
  <nav aria-label="Account" class="absolute inset-x-0 top-0 z-10 flex justify-end gap-2 p-4 sm:p-6">
    {#if signedIn}
      <Link href="/settings/general" class={buttonVariants()}>Settings</Link>
    {:else}
      <Link href="/register" class={buttonVariants()}>Register</Link>
      <Link href="/login" class={buttonVariants({ variant: 'outline' })}>Log in</Link>
    {/if}
  </nav>
  <Hero class="flex min-h-svh flex-col justify-center">
    <HeroBackground>
      <img src={bg} alt="" width="1280" height="853" class="absolute bottom-0 h-[60%] w-full object-cover object-bottom dark:hidden" />
      <div class="absolute inset-0 bg-linear-to-b from-background via-background via-45% to-transparent"></div>
    </HeroBackground>
    <HeroHeader class="max-w-sm!">
      <HeroTitle class="text-3xl!">{appName}</HeroTitle>
      <div class="mt-4 flex flex-col items-center gap-3">
        <p class="text-sm text-muted-foreground">Built with</p>
        <ul class="flex items-center justify-center gap-6">
          {#each technologies as { name, src, invert } (name)}
            <li><img {src} alt={name} class={['h-7 w-auto', invert && 'dark:invert']} /></li>
          {/each}
        </ul>
      </div>
    </HeroHeader>
  </Hero>
</main>
