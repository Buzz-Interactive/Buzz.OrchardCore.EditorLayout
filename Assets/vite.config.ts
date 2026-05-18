import { defineConfig } from 'vite';
import vue2 from '@vitejs/plugin-vue2';
import { resolve } from 'path';

export default defineConfig({
  plugins: [vue2()],
  build: {
    outDir: resolve(__dirname, '../wwwroot/Scripts'),
    emptyOutDir: false,
    lib: {
      entry: resolve(__dirname, 'EditorLayout/main.ts'),
      name: 'EditorLayout',
      fileName: () => 'editor-layout.js',
      formats: ['iife'],
    },
    rollupOptions: {
      external: ['vue'],
      output: {
        globals: {
          vue: 'Vue',
        },
      },
    },
  },
});
