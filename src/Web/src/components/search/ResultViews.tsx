"use client";

import Link from "next/link";
import { formatDay, formatThb, label, type ListingCard } from "@/lib/types";

const pets = (l: ListingCard) => (l.petPolicy === "Allowed" ? "Welcome" : l.petPolicy === "Ask" ? "Ask" : "No");
const freeFrom = (l: ListingCard) => (l.availableFrom ? formatDay(l.availableFrom) : "Now");
const wifi = (l: ListingCard) => (l.wifiSpeedMbps ? `${l.wifiSpeedMbps} Mbps` : "—");

/** "Island Notes": big photos, three across on wide screens. */
export function PhotoGrid({ items }: { items: ListingCard[] }) {
  return (
    <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
      {items.map((l) => (
        <Link key={l.id} href={`/listings/${l.id}`} className="group flex flex-col gap-2">
          <div className="relative aspect-[4/3] overflow-hidden rounded-2xl bg-teal-100">
            {l.coverPhotoUrl && (
              // eslint-disable-next-line @next/next/no-img-element
              <img src={l.coverPhotoUrl} alt="" loading="lazy" className="h-full w-full object-cover transition group-hover:scale-[1.02]" />
            )}
            {(l.previousPriceMonthThb || l.petPolicy === "Allowed") && (
              <span className="absolute bottom-3 left-3 rounded-full bg-white px-3 py-1 text-xs font-semibold text-slate-900">
                {l.previousPriceMonthThb ? "Price reduced" : "Pets welcome"}
              </span>
            )}
          </div>
          <div className="flex justify-between gap-3">
            <h2 className="text-lg font-semibold">{l.title}</h2>
            <span className="whitespace-nowrap text-lg font-semibold">{formatThb(l.priceMonthThb)}</span>
          </div>
          <p className="text-sm text-slate-600">
            {label(l.propertyType)} · {l.bedrooms} bd · {label(l.island)}
            {l.wifiSpeedMbps ? ` · Wi-Fi ${l.wifiSpeedMbps} Mbps` : ""} · free {freeFrom(l).toLowerCase()}
          </p>
        </Link>
      ))}
    </div>
  );
}

/** "Nomad": one row per listing with the facts people compare; up to three can be ticked for comparison. */
export function ResultsTable({ items, selected, toggle }: { items: ListingCard[]; selected: ListingCard[]; toggle: (l: ListingCard) => void }) {
  const isSelected = (l: ListingCard) => selected.some((s) => s.id === l.id);
  return (
    <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
      <table className="w-full min-w-[760px] border-collapse text-sm">
        <thead>
          <tr className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
            {["Compare", "Place", "Rent / month", "Wi-Fi", "Pets", "Free from", "Min stay"].map((h) => (
              <th key={h} className="px-3 py-2 font-semibold">
                {h}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {items.map((l) => (
            <tr key={l.id} className={`border-t border-slate-100 ${isSelected(l) ? "bg-teal-50" : ""}`}>
              <td className="px-3 py-2">
                <input
                  type="checkbox"
                  aria-label={`Compare ${l.title}`}
                  checked={isSelected(l)}
                  disabled={!isSelected(l) && selected.length >= 3}
                  onChange={() => toggle(l)}
                  className="h-4 w-4"
                />
              </td>
              <td className="px-3 py-2">
                <Link href={`/listings/${l.id}`} className="flex items-center gap-3">
                  {l.coverPhotoUrl ? (
                    // eslint-disable-next-line @next/next/no-img-element
                    <img src={l.coverPhotoUrl} alt="" loading="lazy" className="h-10 w-14 rounded object-cover" />
                  ) : (
                    <span className="h-10 w-14 rounded bg-slate-100" />
                  )}
                  <span>
                    <span className="font-semibold text-slate-900">{l.title}</span>
                    <br />
                    <span className="text-xs text-slate-500">
                      {label(l.propertyType)} · {l.bedrooms} bd · {label(l.island)}
                    </span>
                  </span>
                </Link>
              </td>
              <td className="px-3 py-2 font-semibold tabular-nums">
                {formatThb(l.priceMonthThb)}
                {l.previousPriceMonthThb && <span className="ml-1 text-xs font-normal text-amber-800">reduced</span>}
              </td>
              <td className="px-3 py-2 tabular-nums">{wifi(l)}</td>
              <td className="px-3 py-2">{pets(l)}</td>
              <td className="px-3 py-2">{freeFrom(l)}</td>
              <td className="px-3 py-2">{l.minStayMonths} mo</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

const ROWS: [string, (l: ListingCard) => string][] = [
  ["Rent / month", (l) => formatThb(l.priceMonthThb)],
  ["Type", (l) => `${label(l.propertyType)}, ${l.bedrooms} bd`],
  ["Island", (l) => label(l.island)],
  ["Wi-Fi", wifi],
  ["Pets", pets],
  ["Free from", freeFrom],
  ["Min stay", (l) => `${l.minStayMonths} mo`],
  ["Amenities", (l) => l.amenities.map(label).join(", ") || "—"],
];

/** Sticky bar with the picked listings; "Compare" opens them side by side. */
export function CompareTray({
  selected,
  toggle,
  open,
  setOpen,
}: {
  selected: ListingCard[];
  toggle: (l: ListingCard) => void;
  open: boolean;
  setOpen: (open: boolean) => void;
}) {
  if (selected.length === 0) return null;
  return (
    <div className="sticky bottom-0 z-10 -mx-4 space-y-3 bg-slate-900 px-4 py-3 text-sm text-white">
      {open && (
        <div className="overflow-x-auto rounded-lg bg-white text-slate-900">
          <table className="w-full border-collapse">
            <thead>
              <tr>
                <th className="w-32" />
                {selected.map((l) => (
                  <th key={l.id} className="px-3 py-2 text-left">
                    <Link href={`/listings/${l.id}`} className="text-teal-700 underline">
                      {l.title}
                    </Link>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {ROWS.map(([name, value]) => (
                <tr key={name} className="border-t border-slate-100">
                  <th className="px-3 py-2 text-left text-xs font-semibold uppercase text-slate-500">{name}</th>
                  {selected.map((l) => (
                    <td key={l.id} className="px-3 py-2">
                      {value(l)}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <div className="flex flex-wrap items-center gap-2">
        <strong>Compare {selected.length} of 3</strong>
        {selected.map((l) => (
          <button key={l.id} type="button" onClick={() => toggle(l)} className="rounded bg-white/10 px-3 py-1.5" aria-label={`Remove ${l.title} from comparison`}>
            {l.title} ×
          </button>
        ))}
        <button type="button" onClick={() => setOpen(!open)} className="ml-auto rounded bg-teal-300 px-4 py-2 font-semibold text-slate-900" disabled={selected.length < 2}>
          {open ? "Hide comparison" : "Compare side by side"}
        </button>
      </div>
    </div>
  );
}
