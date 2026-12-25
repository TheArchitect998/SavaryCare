import { defineConfig } from 'vite';

export default defineConfig({
  server: {
    proxy: {
      '/auth': {
        target: 'http://verwaltung-api:8080',
        changeOrigin: false,
      },
      '/health': {
        target: 'http://verwaltung-api:8080',
        changeOrigin: false,
      },
    },
  },
});
