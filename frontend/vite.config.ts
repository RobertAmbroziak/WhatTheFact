import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const backend = process.env.WTF_BACKEND ?? 'http://localhost:5180'

// The dev server proxies the API and the SignalR hub, so the browser sees one origin
// and the httpOnly session cookie just works. `host: true` lets phones on the LAN join.
export default defineConfig({
  plugins: [react()],
  server: {
    host: true,
    port: 5173,
    proxy: {
      '/api': { target: backend, changeOrigin: true },
      '/hubs': { target: backend, changeOrigin: true, ws: true },
    },
  },
})
