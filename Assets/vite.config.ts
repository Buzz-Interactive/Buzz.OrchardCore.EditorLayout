import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';
import { resolve } from 'path';

export default defineConfig({
  plugins: [vue()],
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
