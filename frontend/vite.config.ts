import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    // Gọi /api qua proxy tới backend → không cần CORS khi dev.
    proxy: { '/api': 'http://localhost:5074' },
  },
})
