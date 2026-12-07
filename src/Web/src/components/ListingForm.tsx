"use client";

import dynamic from "next/dynamic";
import { useCallback, useState } from "react";
import { buttonClass, ErrorText, Field, inputClass } from "@/components/ui";
import { AMENITIES, ISLANDS, PROPERTY_TYPES, label, type ListingInput } from "@/lib/types";

const LocationPicker = dynamic(() => import("@/components/LocationPicker").then((m) => m.LocationPicker), { ssr: false });

export const emptyListing: ListingInput = {
  title: "",
  description: "",
  propertyType: "Studio",
  priceMonthThb: 20000,
  depositThb: 20000,
  minStayMonths: 1,
  bedrooms: 1,
  bathrooms: 1,
  areaM2: null,
  amenities: ["Wifi", "AirConditioning"],
  wifiSpeedMbps: null,
  island: "KohPhangan",
  latitude: 0,
  longitude: 0,
};

/** Create/edit form. Validation errors come back from the API as readable messages. */
export function ListingForm({ initial, submitLabel, onSubmit }: { initial: ListingInput; submitLabel: string; onSubmit: (input: ListingInput) => Promise<void> }) {
  const [form, setForm] = useState(initial);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const set = (patch: Partial<ListingInput>) => setForm((f) => ({ ...f, ...patch }));
  const onLocation = useCallback((lat: number, lon: number) => setForm((f) => ({ ...f, latitude: lat, longitude: lon })), []);
  const num = (v: string) => (v === "" ? 0 : Number(v));

  return (
    <form
      className="grid gap-3 md:grid-cols-2"
      onSubmit={async (e) => {
        e.preventDefault();
        setBusy(true);
        setError(null);
        try {
          await onSubmit(form);
        } catch (err) {
          setError((err as Error).message);
        } finally {
          setBusy(false);
        }
      }}
    >
      <div className="space-y-3">
        <Field label="Title">
          <input className={inputClass} value={form.title} onChange={(e) => set({ title: e.target.value })} required maxLength={120} />
        </Field>
        <Field label="Description">
          <textarea className={inputClass} rows={6} value={form.description} onChange={(e) => set({ description: e.target.value })} maxLength={4000} />
        </Field>
        <div className="grid grid-cols-2 gap-2">
          <Field label="Type">
            <select className={inputClass} value={form.propertyType} onChange={(e) => set({ propertyType: e.target.value as ListingInput["propertyType"] })}>
              {PROPERTY_TYPES.map((t) => (
                <option key={t}>{t}</option>
              ))}
            </select>
          </Field>
          <Field label="Island">
            <select className={inputClass} value={form.island} onChange={(e) => set({ island: e.target.value as ListingInput["island"] })}>
              {ISLANDS.map((i) => (
                <option key={i} value={i}>
                  {label(i)}
                </option>
              ))}
            </select>
          </Field>
          <Field label="Price per month, ฿">
            <input className={inputClass} type="number" min={1000} value={form.priceMonthThb} onChange={(e) => set({ priceMonthThb: num(e.target.value) })} />
          </Field>
          <Field label="Deposit, ฿">
            <input className={inputClass} type="number" min={0} value={form.depositThb} onChange={(e) => set({ depositThb: num(e.target.value) })} />
          </Field>
          <Field label="Minimum stay, months">
            <input className={inputClass} type="number" min={1} max={24} value={form.minStayMonths} onChange={(e) => set({ minStayMonths: num(e.target.value) })} />
          </Field>
          <Field label="Area, m²">
            <input className={inputClass} type="number" value={form.areaM2 ?? ""} onChange={(e) => set({ areaM2: e.target.value === "" ? null : num(e.target.value) })} />
          </Field>
          <Field label="Bedrooms">
            <input className={inputClass} type="number" min={0} value={form.bedrooms} onChange={(e) => set({ bedrooms: num(e.target.value) })} />
          </Field>
          <Field label="Bathrooms">
            <input className={inputClass} type="number" min={0} value={form.bathrooms} onChange={(e) => set({ bathrooms: num(e.target.value) })} />
          </Field>
        </div>
        <fieldset className="grid grid-cols-2 gap-1 text-sm">
          {AMENITIES.map((a) => (
            <label key={a} className="flex items-center gap-1">
              <input
                type="checkbox"
                checked={form.amenities.includes(a)}
                onChange={(e) => set({ amenities: e.target.checked ? [...form.amenities, a] : form.amenities.filter((x) => x !== a) })}
              />
              {label(a)}
            </label>
          ))}
        </fieldset>
        {form.amenities.includes("Wifi") && (
          <Field label="Wi-Fi speed, Mbps (optional)">
            <input className={inputClass} type="number" value={form.wifiSpeedMbps ?? ""} onChange={(e) => set({ wifiSpeedMbps: e.target.value === "" ? null : num(e.target.value) })} />
          </Field>
        )}
      </div>
      <div className="space-y-3">
        <p className="text-sm font-medium text-slate-700">Location: click the map</p>
        <LocationPicker lat={form.latitude} lon={form.longitude} onChange={onLocation} />
        <ErrorText error={error} />
        <button className={buttonClass} disabled={busy}>
          {submitLabel}
        </button>
      </div>
    </form>
  );
}
