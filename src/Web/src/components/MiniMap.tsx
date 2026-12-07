"use client";

import { useEffect, useRef } from "react";
import * as maplibregl from "maplibre-gl";
import "maplibre-gl/dist/maplibre-gl.css";
import { configureMapWorker, mapStyle } from "@/lib/map";

/** Small map on the listing page; approximate locations are drawn as an area, not a pin. */
export function MiniMap({ lat, lon, approximate }: { lat: number; lon: number; approximate: boolean }) {
  const container = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!container.current) return;
    configureMapWorker();
    const map = new maplibregl.Map({ container: container.current, style: mapStyle, center: [lon, lat], zoom: 14, cooperativeGestures: true });
    map.addControl(new maplibregl.NavigationControl({ showCompass: false }), "top-right");
    if (approximate) {
      map.on("load", () => {
        map.addSource("area", { type: "geojson", data: { type: "Feature", properties: {}, geometry: { type: "Point", coordinates: [lon, lat] } } });
        map.addLayer({
          id: "area",
          type: "circle",
          source: "area",
          paint: { "circle-radius": 40, "circle-color": "#0f766e", "circle-opacity": 0.2, "circle-stroke-color": "#0f766e", "circle-stroke-width": 2 },
        });
      });
    } else {
      new maplibregl.Marker({ color: "#0f766e" }).setLngLat([lon, lat]).addTo(map);
    }
    return () => map.remove();
  }, [lat, lon, approximate]);

  return <div ref={container} className="h-64 w-full rounded border border-slate-200" />;
}
