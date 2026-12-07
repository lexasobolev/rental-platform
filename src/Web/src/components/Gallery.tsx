"use client";

import { useEffect, useRef, useState } from "react";
import { plural, type Photo } from "@/lib/types";

const viewerButton = "absolute rounded-full bg-white/15 px-4 py-3 text-2xl leading-none text-white hover:bg-white/30";

/** Cover + thumbnails; click opens a full-screen viewer with on-screen arrows, swipe, arrow keys and Esc. */
export function Gallery({ photos, title }: { photos: Photo[]; title: string }) {
  const [open, setOpen] = useState<number | null>(null);
  const touchX = useRef<number | null>(null);
  const step = (delta: number) => setOpen((i) => (i === null ? i : (i + delta + photos.length) % photos.length));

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
          <span className="absolute bottom-2 right-2 rounded bg-black/60 px-2 py-0.5 text-xs text-white">{plural(photos.length, "photo")}</span>
        </button>
        <div className="grid grid-cols-2 gap-2">
          {rest.slice(0, 4).map((p, i) => (
            <button key={p.id} onClick={() => setOpen(i + 1)} aria-label={`Open photo ${i + 2}`}>
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={p.url} alt="" className="h-[8.5rem] w-full rounded object-cover object-left" loading="lazy" />
            </button>
          ))}
        </div>
      </div>
      {open !== null && (
        <div
          role="dialog"
          aria-label="Photos"
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/90"
          onClick={() => setOpen(null)}
          onTouchStart={(e) => {
            touchX.current = e.touches[0].clientX;
          }}
          onTouchEnd={(e) => {
            const start = touchX.current;
            touchX.current = null;
            if (start === null) return;
            const dx = e.changedTouches[0].clientX - start;
            if (Math.abs(dx) > 40) step(dx < 0 ? 1 : -1);
          }}
        >
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src={photos[open].url} alt="" className="max-h-[85vh] max-w-[90vw] object-contain" onClick={(e) => e.stopPropagation()} />
          <button type="button" aria-label="Close" className={`${viewerButton} right-3 top-3`} onClick={() => setOpen(null)}>
            ×
          </button>
          {photos.length > 1 && (
            <>
              <button
                type="button"
                aria-label="Previous photo"
                className={`${viewerButton} left-2 top-1/2 -translate-y-1/2`}
                onClick={(e) => {
                  e.stopPropagation();
                  step(-1);
                }}
              >
                ‹
              </button>
              <button
                type="button"
                aria-label="Next photo"
                className={`${viewerButton} right-2 top-1/2 -translate-y-1/2`}
                onClick={(e) => {
                  e.stopPropagation();
                  step(1);
                }}
              >
                ›
              </button>
            </>
          )}
          <p className="absolute bottom-4 text-sm text-white">
            {open + 1} / {photos.length}
          </p>
        </div>
      )}
    </>
  );
}
