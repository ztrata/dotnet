import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import bridge from './vite.bridge'

export default defineConfig(({ command }) => ({
  plugins: [react(), bridge()],
  base: command === 'build' ? '/build/' : '/',
  publicDir: false,
  build: {
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    manifest: 'manifest.json',
    rolldownOptions: { input: 'Resources/app.tsx' },
  },
}))
