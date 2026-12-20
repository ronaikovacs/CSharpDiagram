import { defineConfig } from "vitest/config";

// The engine is published once, before the test files start: they run in parallel.
export default defineConfig({ test: { globalSetup: "./test/globalSetup.ts" } });
