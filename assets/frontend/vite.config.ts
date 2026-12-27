import { fileURLToPath } from 'node:url'

import babel from '@rolldown/plugin-babel'
import tailwindcss from '@tailwindcss/vite'
import react, { reactCompilerPreset } from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const { API_PROXY_TARGET } = loadEnv(mode, '.', 'API_PROXY_')
  const target = API_PROXY_TARGET ? new URL(API_PROXY_TARGET) : undefined
  if (
    target &&
    (target.protocol !== 'https:' || target.href !== `${target.origin}/`)
  ) {
    throw new Error('API_PROXY_TARGET must be an HTTPS origin.')
  }

  return {
    devtools: false,
    plugins: [
      react(),
      babel({ presets: [reactCompilerPreset()] }),
      tailwindcss(),
    ],
    resolve: {
      alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
    },
    server: {
      proxy: target
        ? { '/api/': { target: target.origin, changeOrigin: true } }
        : undefined,
    },
  }
})
