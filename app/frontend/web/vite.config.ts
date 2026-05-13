/// <reference types="vitest/config" />

import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import path from 'path';
import { fileURLToPath } from 'url';
import legacy from '@vitejs/plugin-legacy';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

// https://vite.dev/config/
export default defineConfig({
    plugins: [
        react(),
        legacy({
            targets: ['Safari >= 13'],
        })
    ],

    base: process.env.NODE_ENV === "production" ? "/encuesta/" : "/",

    build: {
        target: "es2019"
    },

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