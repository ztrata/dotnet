import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import bridge from './vite.bridge'

export default defineConfig(({ command }) => ({
  plugins: [react(), tailwindcss(), bridge()],
  base: command === 'build' ? '/build/' : '/',
  publicDir: false,
  resolve: {
    tsconfigPaths: true,
  },
  build: {
    outDir: 'wwwroot/build',
    emptyOutDir: true,
    manifest: 'manifest.json',
    rolldownOptions: { input: 'Resources/app.tsx' },
  },
}))
