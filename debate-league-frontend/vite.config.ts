import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: { port: 3000, strictPort: true }, // the API's CORS only allows http://localhost:3000
  build: { outDir: 'build' },
  test: { include: ['src/**/*.test.{ts,tsx,js,jsx}'], environment: 'jsdom', globals: true, setupFiles: ['./src/setupTests.ts'] },
});
