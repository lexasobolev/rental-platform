import * as maplibregl from "maplibre-gl";
import type { StyleSpecification } from "maplibre-gl";

let workerConfigured = false;

/**
 * Points MapLibre at its worker copied to public/vendor by scripts/copy-maplibre-worker.mjs.
 * Call before creating a map: bundlers do not ship the worker that MapLibre expects next to its module.
 */
export function configureMapWorker() {
  if (workerConfigured) return;
  maplibregl.setWorkerUrl("/vendor/maplibre-gl-worker.mjs");
  workerConfigured = true;
}

/** OpenStreetMap raster tiles; replace with a hosted vector style (NEXT_PUBLIC_MAP_STYLE_URL) for production traffic. */
export const mapStyle: string | StyleSpecification = process.env.NEXT_PUBLIC_MAP_STYLE_URL ?? {
  version: 8,
  sources: {
    osm: {
      type: "raster",
      tiles: ["https://tile.openstreetmap.org/{z}/{x}/{y}.png"],
      tileSize: 256,
      attribution: "© OpenStreetMap contributors",
    },
  },
  layers: [{ id: "osm", type: "raster", source: "osm" }],
};

/** Koh Phangan + Koh Samui + Koh Tao. */
export const islandsCenter: [number, number] = [99.98, 9.7];
