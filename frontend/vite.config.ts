import { fileURLToPath, URL } from 'node:url'

import react from '@vitejs/plugin-react'
import { loadEnv, type Plugin } from 'vite'
import { defineConfig } from 'vitest/config'

import { readBrand } from './src/shared/brand/read'
import { THEMES } from './src/shared/theme/themes'

function brandHtml(mode: string): Plugin {
  const env = loadEnv(mode, process.cwd(), 'VITE_')
  const brand = readBrand(env, THEMES.map((t) => t.id))
  const theme = THEMES.find((t) => t.id === brand.defaultTheme)!
  const favicon = env.VITE_BRAND_FAVICON?.startsWith('/') && !env.VITE_BRAND_FAVICON.startsWith('//') ? env.VITE_BRAND_FAVICON : '/favicon.svg'
  const escape = (v: string) => v.replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`)
  const values: Record<string, string> = { BRAND_NAME: brand.name, BRAND_BG: theme.swatch.bg, BRAND_SCHEME: theme.scheme, BRAND_FAVICON: favicon }
  return {
    name: 'brand-html',
    transformIndexHtml: { order: 'pre', handler: (html) => html.replace(/%(BRAND_[A-Z]+)%/g, (all, key: string) => (key in values ? escape(values[key]!) : all)) },
  }
}

export default defineConfig(({ mode }) => ({
  plugins: [react(), brandHtml(mode)],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  build: {
    target: 'es2022',
    sourcemap: false,
    rollupOptions: {
      output: {
        manualChunks: { vendor: ['react', 'react-dom', 'react-router-dom', '@tanstack/react-query'] },
      },
    },
  },
  server: {
    port: 5173,
    watch: { usePolling: true, interval: 300 },
    proxy: {
      '/api': { target: 'http://localhost:8080', changeOrigin: true },
    },
  },
  preview: { port: 4173 },
  test: {
    environment: 'jsdom',
    globals: false,
    setupFiles: ['src/test/setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
    css: false,
    testTimeout: 20000,
  },
}))
