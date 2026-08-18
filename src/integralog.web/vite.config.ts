import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const apiLocal = 'http://localhost:5080'

// El tablero y la API se sirven del mismo origen en producción. En desarrollo
// el redirector evita CORS y mantiene las rutas idénticas a las de producción.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: apiLocal, changeOrigin: true },
    },
  },
})
