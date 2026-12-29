import { loadEnv } from 'vite'
import { configDefaults, defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig(({ command, mode }) => {
  const env = loadEnv(mode, process.cwd(), 'VITE_')
  if (command === 'build' && !env.VITE_API_URL) {
    throw new Error('VITE_API_URL tanımlı değil. .env.example dosyasını .env.local olarak kopyalayın veya ortam değişkeni verin.')
  }

  return {
    plugins: [react()],
    server: {
      // Backend CORS policy'si bu origin'e izin veriyor
      port: 5173,
      strictPort: true,
    },
    test: {
      // e2e/ Playwright ile çalışır (npm run e2e)
      exclude: [...configDefaults.exclude, 'e2e/**'],
    },
  }
})
