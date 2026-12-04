import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import path from 'path'

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      '@': path.resolve(import.meta.dirname, './src'),
    },
  },
  css: {
    preprocessorOptions: {
      scss: {
      }
    }
  },
  build: {
    outDir: 'dist',
    assetsDir: 'assets',
    sourcemap: true,
    rolldownOptions: {
      output: {
        codeSplitting: {
          groups: [
            { name: 'vendor', test: /[\\/]node_modules[\\/](react|react-dom|scheduler)[\\/]/ },
            { name: 'router', test: /[\\/]node_modules[\\/](react-router|react-router-dom)[\\/]/ },
            { name: 'bootstrap', test: /[\\/]node_modules[\\/](bootstrap|react-bootstrap)[\\/]/ },
            { name: 'smoothie', test: /[\\/]node_modules[\\/]smoothie[\\/]/ },
          ],
        },
      },
    },
  },
  server: {
    port: 1338,
    proxy: {
      '/api': {
        target: 'http://localhost:1338',
        changeOrigin: true,
      },
      '/config': {
        target: 'http://localhost:1338',
        changeOrigin: true,
      },
      '/system': {
        target: 'http://localhost:1338',
        changeOrigin: true,
      },
      '/cron': {
        target: 'http://localhost:1338',
        changeOrigin: true,
      }
    }
  }
})