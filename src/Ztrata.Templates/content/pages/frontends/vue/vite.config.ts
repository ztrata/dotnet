import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import tailwindcss from '@tailwindcss/vite'
import bridge from './vite.bridge'

export default defineConfig(({ command }) => ({
  plugins: [vue(), tailwindcss(), bridge()],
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
