"use client";

import { useEffect, useRef } from "react";
import * as maplibregl from "maplibre-gl";
import type { GeoJSONSource } from "maplibre-gl";
import "maplibre-gl/dist/maplibre-gl.css";
import { configureMapWorker, islandsCenter, mapStyle } from "@/lib/map";
import type { MapPin } from "@/lib/types";

interface Props {
  pins: MapPin[];
  /** "west,south,east,north" to start from instead of the whole gulf (e.g. restored from the address bar). */
  initialBounds?: string | null;
  /** "west,south,east,north" to move the map to whenever it changes (e.g. a place named in smart search). */
  fitTo?: string | null;
  onBoundsChange: (bbox: string) => void;
  onPinClick: (id: string) => void;
}

/** Map with clustered price pins; reports the visible area so the list can follow it. */
export function SearchMap({ pins, initialBounds, fitTo, onBoundsChange, onPinClick }: Props) {
  const container = useRef<HTMLDivElement>(null);
  const startBounds = useRef(initialBounds);
  const map = useRef<maplibregl.Map | null>(null);
  const callbacks = useRef({ onBoundsChange, onPinClick });

  useEffect(() => {
    callbacks.current = { onBoundsChange, onPinClick };
  }, [onBoundsChange, onPinClick]);

  useEffect(() => {
    if (!container.current) return;
    configureMapWorker();
    const start = startBounds.current?.split(",").map(Number);
    const m = new maplibregl.Map({
      container: container.current,
      style: mapStyle,
      ...(start?.length === 4 && start.every(Number.isFinite)
        ? { bounds: [start[0], start[1], start[2], start[3]] as [number, number, number, number] }
        : { center: islandsCenter, zoom: 9 }),
    });
    map.current = m;

    const reportBounds = () => {
      const b = m.getBounds();
      callbacks.current.onBoundsChange([b.getWest(), b.getSouth(), b.getEast(), b.getNorth()].map((v) => v.toFixed(5)).join(","));
    };

    m.on("load", () => {
      m.addSource("pins", { type: "geojson", data: { type: "FeatureCollection", features: [] }, cluster: true, clusterRadius: 40 });
      m.addLayer({
        id: "clusters",
        type: "circle",
        source: "pins",
        filter: ["has", "point_count"],
        paint: { "circle-color": "#0f766e", "circle-radius": 16, "circle-opacity": 0.85 },
      });
      m.addLayer({
        id: "cluster-count",
        type: "symbol",
        source: "pins",
        filter: ["has", "point_count"],
        layout: { "text-field": ["get", "point_count_abbreviated"], "text-size": 12 },
        paint: { "text-color": "#ffffff" },
      });
      m.addLayer({
        id: "pin",
        type: "circle",
        source: "pins",
        filter: ["!", ["has", "point_count"]],
        paint: { "circle-color": "#0f766e", "circle-radius": 7, "circle-stroke-width": 2, "circle-stroke-color": "#fff" },
      });
      m.on("click", "pin", (e) => {
        const id = e.features?.[0]?.properties?.id;
        if (typeof id === "string") callbacks.current.onPinClick(id);
      });
      m.on("click", "clusters", (e) => {
        m.easeTo({ center: e.lngLat, zoom: m.getZoom() + 2 });
      });
      reportBounds();
    });
    m.on("moveend", reportBounds);

    return () => m.remove();
  }, []);

  useEffect(() => {
    const b = fitTo?.split(",").map(Number);
    if (map.current && b?.length === 4 && b.every(Number.isFinite)) map.current.fitBounds([b[0], b[1], b[2], b[3]], { duration: 800 });
  }, [fitTo]);

  useEffect(() => {
    const source = map.current?.getSource("pins") as GeoJSONSource | undefined;
    source?.setData({
      type: "FeatureCollection",
      features: pins.map((p) => ({
        type: "Feature",
        geometry: { type: "Point", coordinates: [p.longitude, p.latitude] },
        properties: { id: p.id, price: p.priceMonthThb },
      })),
    });
  }, [pins]);

  return <div ref={container} className="h-full min-h-80 w-full rounded" />;
}
