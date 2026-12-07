"use client";

import dynamic from "next/dynamic";
import { useCallback, useState } from "react";
import type { MapFocus } from "@/components/LocationPicker";
import { buttonClass, ErrorText, Field, inputClass } from "@/components/ui";
import { AMENITIES, AREAS, ISLAND_VIEW, ISLANDS, PET_POLICIES, PROPERTY_TYPES, label, type Island, type ListingInput } from "@/lib/types";

const LocationPicker = dynamic(() => import("@/components/LocationPicker").then((m) => m.LocationPicker), { ssr: false });

/** Form state: numbers the owner has not typed yet are empty strings, so nothing is pre-filled by accident. */
export type ListingDraft = Omit<ListingInput, "priceMonthThb" | "depositThb" | "propertyType"> & {
  priceMonthThb: number | "";
  depositThb: number | "";
  propertyType: ListingInput["propertyType"] | "";
};

export const emptyListing: ListingDraft = {
  title: "",
  description: "",
  propertyType: "",
  priceMonthThb: "",
  depositThb: "",
  minStayMonths: 1,
  bedrooms: 1,
  bathrooms: 1,
  areaM2: null,
  amenities: [],
  wifiSpeedMbps: null,
  island: "KohPhangan",
  latitude: 0,
  longitude: 0,
  petPolicy: "Ask",
  furnished: false,
  availableFrom: null,
  electricityIncluded: false,
  electricityRateThb: null,
  waterIncluded: false,
  internetIncluded: false,
};

interface Props {
  initial: ListingDraft;
  submitLabel: string;
  onSubmit: (input: ListingInput) => Promise<void>;
}

/** Create/edit form. Validation errors come back from the API as readable messages. */
export function ListingForm({ initial, submitLabel, onSubmit }: Props) {
  const [form, setForm] = useState(initial);
  const [focus, setFocus] = useState<MapFocus | null>(initial.latitude === 0 ? ISLAND_VIEW[initial.island] : null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  // After the first submit the missing fields are listed together and recomputed as the user fills them in,
  // so a message never outlives the problem it describes.
  const [submitted, setSubmitted] = useState(false);
  const missing = [
    form.propertyType === "" && "choose the type of property",
    form.priceMonthThb === "" && "enter the monthly price",
    form.latitude === 0 && form.longitude === 0 && "set the location: click the map where the property is",
  ].filter((m): m is string => Boolean(m));
  const problems = submitted && missing.length ? `Please ${missing.join("; ")}.` : null;
  const set = (patch: Partial<ListingDraft>) => setForm((f) => ({ ...f, ...patch }));
  const onLocation = useCallback((lat: number, lon: number) => setForm((f) => ({ ...f, latitude: lat, longitude: lon })), []);
  const num = (v: string) => (v === "" ? "" : Number(v));
  const optional = (v: string) => (v === "" ? null : Number(v));

  const chooseIsland = (island: Island) => {
    set({ island });
    setFocus(ISLAND_VIEW[island]);
  };

  return (
    <form
      className="grid gap-4 md:grid-cols-2"
      onSubmit={async (e) => {
        e.preventDefault();
        setError(null);
        setSubmitted(true);
        // The second check repeats part of `missing` so TypeScript narrows the empty-string cases away.
        if (missing.length || form.propertyType === "" || form.priceMonthThb === "") return;
        setBusy(true);
        try {
          await onSubmit({
            ...form,
            propertyType: form.propertyType,
            priceMonthThb: form.priceMonthThb,
            depositThb: form.depositThb === "" ? 0 : form.depositThb,
            wifiSpeedMbps: form.amenities.includes("Wifi") ? form.wifiSpeedMbps : null,
            electricityRateThb: form.electricityIncluded ? null : form.electricityRateThb,
          });
        } catch (err) {
          setError((err as Error).message);
        } finally {
          setBusy(false);
        }
      }}
    >
      <div className="space-y-3">
        <Field label="Title">
          <input className={inputClass} value={form.title} onChange={(e) => set({ title: e.target.value })} required maxLength={120} placeholder="e.g. 2BR pool house near Thong Sala" />
        </Field>
        <Field label="Description">
          <textarea className={inputClass} rows={5} value={form.description} onChange={(e) => set({ description: e.target.value })} maxLength={4000} placeholder="What makes the place good to live in: view, quiet, distance to the beach, shops…" />
        </Field>
        <div className="grid grid-cols-2 gap-2">
          <Field label="Type">
            <select
              className={inputClass}
              aria-invalid={submitted && form.propertyType === ""}
              value={form.propertyType}
              onChange={(e) => set({ propertyType: e.target.value as ListingDraft["propertyType"] })}>
              <option value="">Choose…</option>
              {PROPERTY_TYPES.map((t) => (
                <option key={t}>{t}</option>
              ))}
            </select>
          </Field>
          <Field label="Available from">
            <input className={inputClass} type="date" value={form.availableFrom ?? ""} onChange={(e) => set({ availableFrom: e.target.value || null })} />
          </Field>
          <Field label="Price per month, ฿">
            <input
              className={inputClass}
              type="number"
              min={1000}
              placeholder="e.g. 30000"
              aria-invalid={submitted && form.priceMonthThb === ""}
              value={form.priceMonthThb} onChange={(e) => set({ priceMonthThb: num(e.target.value) })} />
          </Field>
          <Field label="Deposit, ฿">
            <input className={inputClass} type="number" min={0} placeholder="usually 1–2 months" value={form.depositThb} onChange={(e) => set({ depositThb: num(e.target.value) })} />
          </Field>
          <Field label="Minimum stay, months">
            <input className={inputClass} type="number" min={1} max={24} value={form.minStayMonths} onChange={(e) => set({ minStayMonths: Number(e.target.value) })} />
          </Field>
          <Field label="Area, m²">
            <input className={inputClass} type="number" value={form.areaM2 ?? ""} onChange={(e) => set({ areaM2: optional(e.target.value) })} />
          </Field>
          <Field label="Bedrooms">
            <input className={inputClass} type="number" min={0} value={form.bedrooms} onChange={(e) => set({ bedrooms: Number(e.target.value) })} />
          </Field>
          <Field label="Bathrooms">
            <input className={inputClass} type="number" min={0} value={form.bathrooms} onChange={(e) => set({ bathrooms: Number(e.target.value) })} />
          </Field>
          <Field label="Pets">
            <select className={inputClass} value={form.petPolicy} onChange={(e) => set({ petPolicy: e.target.value as ListingDraft["petPolicy"] })}>
              {PET_POLICIES.map((p) => (
                <option key={p} value={p}>
                  {label(p)}
                </option>
              ))}
            </select>
          </Field>
          <label className="flex items-center gap-2 self-end pb-2 text-sm">
            <input type="checkbox" aria-label="Furnished" checked={form.furnished} onChange={(e) => set({ furnished: e.target.checked })} />
            Furnished
          </label>
        </div>

        <fieldset className="space-y-1 rounded border border-slate-200 p-2 text-sm">
          <legend className="px-1 font-medium text-slate-700">Included in the rent</legend>
          <label className="flex items-center gap-2">
            <input type="checkbox" aria-label="Electricity included" checked={form.electricityIncluded} onChange={(e) => set({ electricityIncluded: e.target.checked })} />
            Electricity
          </label>
          {!form.electricityIncluded && (
            <label className="ml-6 flex items-center gap-2">
              Electricity rate, ฿ per unit
              <input className={`${inputClass} w-24`} type="number" step="0.5" aria-label="Electricity rate per unit" value={form.electricityRateThb ?? ""} onChange={(e) => set({ electricityRateThb: optional(e.target.value) })} placeholder="e.g. 7" />
            </label>
          )}
          <label className="flex items-center gap-2">
            <input type="checkbox" aria-label="Water included" checked={form.waterIncluded} onChange={(e) => set({ waterIncluded: e.target.checked })} />
            Water
          </label>
          <label className="flex items-center gap-2">
            <input type="checkbox" aria-label="Internet included" checked={form.internetIncluded} onChange={(e) => set({ internetIncluded: e.target.checked })} />
            Internet
          </label>
        </fieldset>

        <fieldset className="grid grid-cols-2 gap-1 text-sm">
          <legend className="mb-1 font-medium text-slate-700">Amenities</legend>
          {AMENITIES.map((a) => (
            <label key={a} className="flex items-center gap-1">
              <input
                type="checkbox"
                aria-label={label(a)}
                checked={form.amenities.includes(a)}
                onChange={(e) => set({ amenities: e.target.checked ? [...form.amenities, a] : form.amenities.filter((x) => x !== a) })}
              />
              {label(a)}
            </label>
          ))}
        </fieldset>
        {form.amenities.includes("Wifi") && (
          <Field label="Wi-Fi speed, Mbps (optional)">
            <input className={inputClass} type="number" value={form.wifiSpeedMbps ?? ""} onChange={(e) => set({ wifiSpeedMbps: optional(e.target.value) })} />
          </Field>
        )}
      </div>

      <div className="space-y-3">
        <Field label="Island">
          <select className={inputClass} value={form.island} onChange={(e) => chooseIsland(e.target.value as Island)}>
            {ISLANDS.map((i) => (
              <option key={i} value={i}>
                {label(i)}
              </option>
            ))}
          </select>
        </Field>
        <div className="flex flex-wrap gap-1 text-xs">
          <span className="self-center text-slate-500">Go to:</span>
          {AREAS[form.island].map((a) => (
            <button type="button" key={a.name} className="rounded border border-slate-300 px-2 py-0.5 hover:bg-slate-50" onClick={() => setFocus({ lat: a.lat, lon: a.lon, zoom: 15 })}>
              {a.name}
            </button>
          ))}
        </div>
        <p className="text-sm text-slate-600">
          Click the map where the property is (drag the pin to adjust). Tenants see only the approximate area (about 100 m), not the exact house.
        </p>
        <LocationPicker lat={form.latitude} lon={form.longitude} focus={focus} onChange={onLocation} />
        <p className="text-xs text-slate-500">{form.latitude !== 0 ? "Location set ✓" : "Location not set yet"}</p>
        <ErrorText error={problems ?? error} />
        <button className={buttonClass} disabled={busy}>
          {busy ? "Saving…" : submitLabel}
        </button>
      </div>
    </form>
  );
}
