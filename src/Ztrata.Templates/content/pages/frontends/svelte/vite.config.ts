import { defineConfig } from 'vite'
import { svelte } from '@sveltejs/vite-plugin-svelte'
import bridge from './vite.bridge'

export default defineConfig(({ command }) => ({
  plugins: [svelte(), bridge()],
  base: command === 'build' ? '/build/' : '/',
  publicDir: false,
  build: {
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    manifest: 'manifest.json',
    rolldownOptions: { input: 'Resources/app.ts' },
  },
}))
