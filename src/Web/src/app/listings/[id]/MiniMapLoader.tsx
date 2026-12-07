"use client";

import dynamic from "next/dynamic";

// MapLibre needs the browser; this wrapper lets the server-rendered listing page include the map.
export const MiniMapLoader = dynamic(() => import("@/components/MiniMap").then((m) => m.MiniMap), {
  ssr: false,
  loading: () => <div className="h-64 w-full rounded bg-slate-100" />,
});
