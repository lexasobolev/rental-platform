"use client";

import { SmartSearch, type InterpretedSearch } from "@/components/SmartSearch";
import dynamic from "next/dynamic";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useState } from "react";
import { ListingCardView } from "@/components/ListingCardView";
import { ErrorText, inputClass } from "@/components/ui";
import { api } from "@/lib/api";
import { AMENITIES, ISLANDS, PROPERTY_TYPES, label, plural, type ListingCard, type MapPin, type Page } from "@/lib/types";

// MapLibre needs the browser (window, WebGL).
const SearchMap = dynamic(() => import("@/components/SearchMap").then((m) => m.SearchMap), { ssr: false });

interface Filters {
  island: string;
  type: string;
  priceMin: string;
  priceMax: string;
  stayMonths: string;
  bedroomsMin: string;
  amenities: string[];
  sort: string;
  pets: boolean;
  moveIn: string;
}

const emptyFilters: Filters = {
  island: "",
  type: "",
  priceMin: "",
  priceMax: "",
  stayMonths: "",
  bedroomsMin: "",
  amenities: [],
  sort: "newest",
  pets: false,
  moveIn: "",
};

const TEXT_KEYS = ["island", "type", "priceMin", "priceMax", "stayMonths", "bedroomsMin", "sort", "moveIn"] as const;

/** Filters live in the address bar, so a search can be bookmarked, shared and restored with Back. */
function filtersFromUrl(): Filters {
  if (typeof window === "undefined") return emptyFilters;
  const q = new URLSearchParams(window.location.search);
  const f: Filters = { ...emptyFilters };
  for (const key of TEXT_KEYS) f[key] = q.get(key) ?? emptyFilters[key];
  f.amenities = (q.get("amenities") ?? "").split(",").filter(Boolean);
  f.pets = q.get("pets") === "true";
  return f;
}

function toQuery(filters: Filters, bbox: string | null, page: number) {
  const q = new URLSearchParams();
  for (const key of TEXT_KEYS) {
    if (filters[key] && !(key === "sort" && filters[key] === "newest")) q.set(key, filters[key]);
  }
  if (filters.amenities.length) q.set("amenities", filters.amenities.join(","));
  if (filters.pets) q.set("pets", "true");
  if (bbox) q.set("bbox", bbox);
  q.set("page", String(page));
  return q;
}

export default function SearchPage() {
  const router = useRouter();
  const [filters, setFilters] = useState<Filters>(emptyFilters);
  const [ready, setReady] = useState(false);
  const [bbox, setBbox] = useState<string | null>(null);
  const [followMap, setFollowMap] = useState(false);
  // Read once on the client for the map's starting view; it is not rendered, so it cannot cause a hydration mismatch.
  const [initialArea] = useState(() => (typeof window === "undefined" ? null : new URLSearchParams(window.location.search).get("area")));
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<Page<ListingCard> | null>(null);
  const [pins, setPins] = useState<MapPin[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [fitTo, setFitTo] = useState<string | null>(null);

  // Read filters from the address bar after hydration (the server render has no URL query).
  useEffect(() => {
    queueMicrotask(() => {
      setFilters(filtersFromUrl());
      setFollowMap(new URLSearchParams(window.location.search).has("area"));
      setReady(true);
    });
  }, []);

  useEffect(() => {
    if (!ready) return;
    const area = followMap ? bbox : null;
    const query = toQuery(filters, area, page);
    const shareable = toQuery(filters, null, 1);
    shareable.delete("page");
    // The map-area filter is part of the search too, so it survives a reload.
    if (area) shareable.set("area", area);
    window.history.replaceState(null, "", shareable.size ? `/?${shareable}` : "/");
    let cancelled = false;
    api<Page<ListingCard>>(`/api/listings?${query}`)
      .then((r) => {
        if (!cancelled) {
          setResult(r);
          setError(null);
        }
      })
      .catch((e: Error) => !cancelled && setError(e.message));
    if (bbox) {
      const pinQuery = toQuery(filters, bbox, 1);
      pinQuery.delete("page");
      api<MapPin[]>(`/api/listings/map?${pinQuery}`)
        .then((p) => !cancelled && setPins(p))
        .catch(() => undefined);
    }
    return () => {
      cancelled = true;
    };
  }, [filters, bbox, followMap, page, ready]);

  const update = (patch: Partial<Filters>) => {
    setFilters((f) => ({ ...f, ...patch }));
    setPage(1);
  };

  // Smart search replaces all filters; a named place turns on the map-area filter and moves the map there.
  const applySmart = (s: InterpretedSearch) => {
    const p = s.parameters;
    update({
      ...emptyFilters,
      island: p.island ?? "",
      type: p.type ?? "",
      priceMin: p.priceMin?.toString() ?? "",
      priceMax: p.priceMax?.toString() ?? "",
      stayMonths: p.stayMonths?.toString() ?? "",
      bedroomsMin: p.bedroomsMin?.toString() ?? "",
      amenities: p.amenities ? p.amenities.split(",") : [],
      pets: p.pets === true,
      moveIn: p.moveIn ?? "",
    });
    setFollowMap(Boolean(p.bbox));
    if (p.bbox) {
      setBbox(p.bbox);
      setFitTo(p.bbox);
    }
  };

  const onBoundsChange = useCallback((value: string) => {
    setBbox(value);
    setPage(1);
  }, []);
  const onPinClick = useCallback((id: string) => router.push(`/listings/${id}`), [router]);

  const pages = result ? Math.max(1, Math.ceil(result.totalCount / result.pageSize)) : 1;

  return (
    <div className="space-y-4">
      <SmartSearch onApply={applySmart} />
      <div className="grid gap-4 lg:grid-cols-[18rem_1fr_1fr]">
        <aside className="space-y-3 text-sm">
          <h1 className="text-lg font-semibold">Monthly rentals</h1>
          <select className={inputClass} value={filters.island} onChange={(e) => update({ island: e.target.value })} aria-label="Island">
            <option value="">All islands</option>
            {ISLANDS.map((i) => (
              <option key={i} value={i}>
                {label(i)}
              </option>
            ))}
          </select>
          <select className={inputClass} value={filters.type} onChange={(e) => update({ type: e.target.value })} aria-label="Property type">
            <option value="">Any type</option>
            {PROPERTY_TYPES.map((t) => (
              <option key={t} value={t}>
                {t}
              </option>
            ))}
          </select>
          <div className="flex gap-2">
            <input className={`${inputClass} w-full`} placeholder="Min ฿" inputMode="numeric" value={filters.priceMin} onChange={(e) => update({ priceMin: e.target.value })} />
            <input className={`${inputClass} w-full`} placeholder="Max ฿" inputMode="numeric" value={filters.priceMax} onChange={(e) => update({ priceMax: e.target.value })} />
          </div>
          <div className="flex gap-2">
            <input className={`${inputClass} w-full`} placeholder="Stay, months" inputMode="numeric" value={filters.stayMonths} onChange={(e) => update({ stayMonths: e.target.value })} />
            <input className={`${inputClass} w-full`} placeholder="Bedrooms ≥" inputMode="numeric" value={filters.bedroomsMin} onChange={(e) => update({ bedroomsMin: e.target.value })} />
          </div>
          <label className="flex flex-col gap-1">
            <span className="text-slate-600">Move-in date</span>
            <input type="date" className={inputClass} value={filters.moveIn} onChange={(e) => update({ moveIn: e.target.value })} />
          </label>
          <label className="flex items-center gap-2">
            <input type="checkbox" aria-label="Pets welcome" checked={filters.pets} onChange={(e) => update({ pets: e.target.checked })} />
            Coming with a pet
          </label>
          <fieldset className="grid grid-cols-2 gap-1">
            {AMENITIES.map((a) => (
              <label key={a} className="flex items-center gap-1">
                <input
                  type="checkbox"
                  aria-label={label(a)}
                  checked={filters.amenities.includes(a)}
                  onChange={(e) =>
                    update({ amenities: e.target.checked ? [...filters.amenities, a] : filters.amenities.filter((x) => x !== a) })
                  }
                />
                {label(a)}
              </label>
            ))}
          </fieldset>
          <select className={inputClass} value={filters.sort} onChange={(e) => update({ sort: e.target.value })} aria-label="Sort">
            <option value="newest">Newest first</option>
            <option value="price_asc">Price: low to high</option>
            <option value="price_desc">Price: high to low</option>
          </select>
          <label className="flex items-center gap-2">
            <input type="checkbox" aria-label="Only show listings in the map area" checked={followMap} onChange={(e) => { setFollowMap(e.target.checked); setPage(1); }} />
            Only in the visible map area
          </label>
          <button className="text-teal-700 underline" onClick={() => update(emptyFilters)}>
            Reset filters
          </button>
        </aside>

        <section className="space-y-2">
          <ErrorText error={error} />
          <p className="text-sm text-slate-600">{result ? plural(result.totalCount, "listing") : "Loading…"}</p>
          {result?.totalCount === 0 && (
            <p className="rounded bg-slate-100 p-3 text-sm">
              Nothing matches.{" "}
              {followMap ? "You are searching only in the visible map area — zoom out or untick “Only in the visible map area”." : "Try removing a filter."}
            </p>
          )}
          {result?.items.map((l) => <ListingCardView key={l.id} listing={l} />)}
          {pages > 1 && (
            <div className="flex items-center gap-2 text-sm">
              <button disabled={page <= 1} onClick={() => setPage(page - 1)} className="disabled:opacity-40">
                ← Prev
              </button>
              <span>
                {page} / {pages}
              </span>
              <button disabled={page >= pages} onClick={() => setPage(page + 1)} className="disabled:opacity-40">
                Next →
              </button>
            </div>
          )}
        </section>

        <section className="h-[70vh] lg:sticky lg:top-4">
          <SearchMap pins={pins} initialBounds={initialArea} fitTo={fitTo} onBoundsChange={onBoundsChange} onPinClick={onPinClick} />
        </section>
      </div>
    </div>
  );
}
