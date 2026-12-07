"use client";

import { useEffect, useRef } from "react";
import * as maplibregl from "maplibre-gl";
import "maplibre-gl/dist/maplibre-gl.css";
import { configureMapWorker, islandsCenter, mapStyle } from "@/lib/map";

/** Click (or drag the marker) to set the property's location. */
export function LocationPicker({ lat, lon, onChange }: { lat: number; lon: number; onChange: (lat: number, lon: number) => void }) {
  const container = useRef<HTMLDivElement>(null);
  const marker = useRef<maplibregl.Marker | null>(null);
  const changed = useRef(onChange);

  useEffect(() => {
    changed.current = onChange;
  }, [onChange]);

  useEffect(() => {
    if (!container.current) return;
    configureMapWorker();
    const hasPoint = lat !== 0 || lon !== 0;
    const map = new maplibregl.Map({
      container: container.current,
      style: mapStyle,
      center: hasPoint ? [lon, lat] : islandsCenter,
      zoom: hasPoint ? 14 : 9,
    });
    const m = new maplibregl.Marker({ draggable: true });
    if (hasPoint) m.setLngLat([lon, lat]).addTo(map);
    m.on("dragend", () => {
      const p = m.getLngLat();
      changed.current(p.lat, p.lng);
    });
    map.on("click", (e) => {
      m.setLngLat(e.lngLat).addTo(map);
      changed.current(e.lngLat.lat, e.lngLat.lng);
    });
    marker.current = m;
    return () => map.remove();
    // The map is created once; later prop changes come from this map itself.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return <div ref={container} className="h-72 w-full rounded border border-slate-300" />;
}
