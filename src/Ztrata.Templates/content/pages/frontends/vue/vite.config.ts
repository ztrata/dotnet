import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import bridge from './vite.bridge'

export default defineConfig(({ command }) => ({
  plugins: [vue(), bridge()],
  base: command === 'build' ? '/build/' : '/',
  publicDir: false,
  build: {
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    manifest: 'manifest.json',
    rolldownOptions: { input: 'Resources/app.ts' },
  },
}))
