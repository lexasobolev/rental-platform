"use client";

import { useEffect, useState } from "react";
import type { Photo } from "@/lib/types";

/** Cover + thumbnails; click opens a full-screen viewer (arrow keys and Esc work). */
export function Gallery({ photos, title }: { photos: Photo[]; title: string }) {
  const [open, setOpen] = useState<number | null>(null);

  useEffect(() => {
    if (open === null) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") setOpen(null);
      if (e.key === "ArrowRight") setOpen((i) => (i === null ? i : (i + 1) % photos.length));
      if (e.key === "ArrowLeft") setOpen((i) => (i === null ? i : (i - 1 + photos.length) % photos.length));
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open, photos.length]);

  if (photos.length === 0) return null;
  const [cover, ...rest] = photos;

  return (
    <>
      <div className="grid gap-2 sm:grid-cols-[2fr_1fr]">
        <button onClick={() => setOpen(0)} className="relative" aria-label="Open photos">
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src={cover.url} alt={title} className="h-72 w-full rounded object-cover" />
          <span className="absolute bottom-2 right-2 rounded bg-black/60 px-2 py-0.5 text-xs text-white">{photos.length} photos</span>
        </button>
        <div className="grid grid-cols-2 gap-2">
          {rest.slice(0, 4).map((p, i) => (
            <button key={p.id} onClick={() => setOpen(i + 1)} aria-label={`Open photo ${i + 2}`}>
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={p.url} alt="" className="h-[8.5rem] w-full rounded object-cover" loading="lazy" />
            </button>
          ))}
        </div>
      </div>
      {open !== null && (
        <div role="dialog" aria-label="Photos" className="fixed inset-0 z-50 flex items-center justify-center bg-black/90" onClick={() => setOpen(null)}>
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src={photos[open].url} alt="" className="max-h-[85vh] max-w-[90vw] object-contain" onClick={(e) => e.stopPropagation()} />
          <p className="absolute bottom-4 text-sm text-white">
            {open + 1} / {photos.length} · ← → to browse, Esc to close
          </p>
        </div>
      )}
    </>
  );
}
