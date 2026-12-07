// MapLibre loads its web worker from a URL next to its own module (import.meta.url).
// Bundlers (Turbopack/webpack) do not emit that file, so we copy it to public/ and point MapLibre at it
// (see src/lib/map.ts). Runs automatically after `npm install` / `npm ci`.
import { copyFileSync, mkdirSync, readFileSync } from "node:fs";
import { createRequire } from "node:module";
import { dirname, join } from "node:path";

const require = createRequire(import.meta.url);
const packageJson = require.resolve("maplibre-gl/package.json");
const { version } = JSON.parse(readFileSync(packageJson, "utf8"));
const source = join(dirname(packageJson), "dist", "maplibre-gl-worker.mjs");
const targetDir = join(import.meta.dirname, "..", "public", "vendor");

mkdirSync(targetDir, { recursive: true });
copyFileSync(source, join(targetDir, "maplibre-gl-worker.mjs"));
console.log(`Copied MapLibre ${version} worker to public/vendor`);
