import { defineConfig } from 'vite'
import { svelte } from '@sveltejs/vite-plugin-svelte'
import tailwindcss from '@tailwindcss/vite'
import bridge from './vite.bridge'

export default defineConfig(({ command }) => ({
  plugins: [svelte(), tailwindcss(), bridge()],
  base: command === 'build' ? '/build/' : '/',
  publicDir: false,
  resolve: {
    tsconfigPaths: true,
  },
  build: {
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    manifest: 'manifest.json',
    rolldownOptions: { input: 'Resources/app.ts' },
  },
}))
