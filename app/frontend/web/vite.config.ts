/// <reference types="vitest/config" />

import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import path from 'path';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

// https://vite.dev/config/
export default defineConfig({
    plugins: [react()],

    root: ".",

    resolve: {
        alias: {
            context: path.resolve(__dirname, "context"),
        },
    },

    test: {
        globals: true,                 
        environment: 'jsdom',
        setupFiles: './setup.ts',
        reporters: ['default'],
        maxConcurrency: 1,
        testTimeout: 50000,
        hookTimeout: 1000,
    },
});