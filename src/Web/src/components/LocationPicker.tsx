"use client";

import { useEffect, useRef } from "react";
import * as maplibregl from "maplibre-gl";
import "maplibre-gl/dist/maplibre-gl.css";
import { configureMapWorker, islandsCenter, mapStyle } from "@/lib/map";

export interface MapFocus {
  lat: number;
  lon: number;
  zoom: number;
}

interface Props {
  lat: number;
  lon: number;
  /** Where to look: changes when the owner picks an island or an area. */
  focus: MapFocus | null;
  onChange: (lat: number, lon: number) => void;
}

/** Click the map (or drag the pin) to set the property's location. */
export function LocationPicker({ lat, lon, focus, onChange }: Props) {
  const container = useRef<HTMLDivElement>(null);
  const map = useRef<maplibregl.Map | null>(null);
  const changed = useRef(onChange);

  useEffect(() => {
    changed.current = onChange;
  }, [onChange]);

  useEffect(() => {
    if (!container.current) return;
    configureMapWorker();
    const hasPoint = lat !== 0 || lon !== 0;
    const m = new maplibregl.Map({
      container: container.current,
      style: mapStyle,
      center: hasPoint ? [lon, lat] : focus ? [focus.lon, focus.lat] : islandsCenter,
      zoom: hasPoint ? 15 : focus?.zoom ?? 9,
    });
    const marker = new maplibregl.Marker({ draggable: true, color: "#0f766e" });
    if (hasPoint) marker.setLngLat([lon, lat]).addTo(m);
    marker.on("dragend", () => {
      const p = marker.getLngLat();
      changed.current(p.lat, p.lng);
    });
    m.on("click", (e) => {
      marker.setLngLat(e.lngLat).addTo(m);
      changed.current(e.lngLat.lat, e.lngLat.lng);
    });
    m.addControl(new maplibregl.NavigationControl({ showCompass: false }), "top-right");
    map.current = m;
    return () => m.remove();
    // The map is created once; later position changes come from this map itself or from `focus`.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (focus) map.current?.flyTo({ center: [focus.lon, focus.lat], zoom: focus.zoom });
  }, [focus]);

  return <div ref={container} className="h-80 w-full rounded border border-slate-300" />;
}
