"use client";

import { useCallback, useEffect, useState } from "react";
import { ListingNotes } from "@/components/ListingNotes";
import { ListingForm, type ListingDraft } from "@/components/ListingForm";
import { buttonClass, ErrorText, RequireSignIn, secondaryButtonClass, Toast } from "@/components/ui";
import { api, del, post, put } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { label, type ListingStatus, type ListingView, type Photo } from "@/lib/types";

const ACTIONS: Record<string, { action: string; label: string; primary?: boolean }[]> = {
  Draft: [{ action: "publish", label: "Publish", primary: true }, { action: "archive", label: "Delete draft" }],
  Active: [{ action: "pause", label: "Mark as rented" }, { action: "archive", label: "Archive" }],
  Paused: [{ action: "resume", label: "Available again", primary: true }, { action: "archive", label: "Archive" }],
  PendingReview: [{ action: "archive", label: "Archive" }],
};

const RESULT: Partial<Record<ListingStatus, string>> = {
  Active: "Published: tenants can now find it in search.",
  PendingReview: "Sent to a moderator for a quick check. It appears in search once approved.",
  Paused: "Hidden from search. Click “Available again” when it is free.",
  Archived: "Archived.",
};

function toDraft(l: ListingView): ListingDraft {
  return {
    title: l.title,
    description: l.description,
    propertyType: l.propertyType,
    priceMonthThb: l.priceMonthThb,
    depositThb: l.depositThb,
    minStayMonths: l.minStayMonths,
    bedrooms: l.bedrooms,
    bathrooms: l.bathrooms,
    areaM2: l.areaM2,
    amenities: l.amenities.filter((a) => a !== "PetsAllowed"),
    wifiSpeedMbps: l.wifiSpeedMbps,
    island: l.island,
    latitude: l.latitude,
    longitude: l.longitude,
    petPolicy: l.petPolicy,
    furnished: l.furnished,
    availableFrom: l.availableFrom,
    electricityIncluded: l.electricityIncluded,
    electricityRateThb: l.electricityRateThb,
    waterIncluded: l.waterIncluded,
    internetIncluded: l.internetIncluded,
  };
}

export function EditListing({ id }: { id: string }) {
  const { user, loading } = useAuth();
  const [listing, setListing] = useState<ListingView | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [uploading, setUploading] = useState(0);

  const load = useCallback(async () => {
    try {
      const l = await api<ListingView>(`/api/listings/${id}`);
      setListing(l);
      return l;
    } catch (e) {
      setError((e as Error).message);
      return null;
    }
  }, [id]);

  useEffect(() => {
    if (!user) return;
    api<ListingView>(`/api/listings/${id}`)
      .then(setListing)
      .catch((e: Error) => setError(e.message));
  }, [user, id]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;
  if (!listing) return <ErrorText error={error} />;

  const run = async (action: () => Promise<unknown>, message?: string) => {
    setError(null);
    try {
      await action();
      await load();
      if (message) setToast(message);
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const changeStatus = async (action: string) => {
    if (action === "archive" && !window.confirm("Archive this listing? Tenants will no longer see it.")) return;
    if (action === "pause" && !window.confirm("Mark as rented? It disappears from search until you click “Available again”.")) return;
    setError(null);
    try {
      await post(`/api/listings/${id}/${action}`);
      const updated = await load();
      if (updated) setToast(RESULT[updated.status] ?? `Status: ${label(updated.status)}`);
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const movePhoto = (photos: Photo[], index: number, delta: number) => {
    const order = photos.map((p) => p.id);
    const [moved] = order.splice(index, 1);
    order.splice(index + delta, 0, moved);
    return run(() => put(`/api/listings/${id}/photos/order`, { photoIds: order }));
  };

  const hasPhotos = listing.photos.length > 0;
  const canPublish = listing.status !== "Draft" || hasPhotos;

  return (
    <div className="space-y-6">
      <ListingNotes listingId={id} />
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="mr-auto text-xl font-semibold">{listing.title}</h1>
        <span className="rounded bg-slate-100 px-2 py-1 text-sm">{label(listing.status)}</span>
        {(ACTIONS[listing.status] ?? []).map((a) => (
          <button
            key={a.action}
            className={a.primary ? buttonClass : secondaryButtonClass}
            disabled={a.action === "publish" && !canPublish}
            title={a.action === "publish" && !canPublish ? "Add at least one photo first" : undefined}
            onClick={() => changeStatus(a.action)}
          >
            {a.label}
          </button>
        ))}
        <a className="text-sm text-teal-700 underline" href={`/listings/${id}`}>
          View as tenants see it
        </a>
      </div>

      {listing.status === "Draft" && (
        <ul className="flex flex-wrap gap-4 rounded bg-slate-100 p-3 text-sm">
          <li>✓ Details</li>
          <li>{listing.latitude !== 0 ? "✓" : "○"} Location</li>
          <li className={hasPhotos ? "" : "font-semibold text-amber-800"}>{hasPhotos ? "✓" : "○"} At least one photo</li>
          <li className="text-slate-500">then Publish</li>
        </ul>
      )}
      {listing.hiddenReason && <p className="rounded bg-red-50 p-2 text-sm text-red-700">Hidden by a moderator: {listing.hiddenReason}</p>}
      {listing.status === "PendingReview" && <p className="rounded bg-amber-50 p-2 text-sm text-amber-800">{RESULT.PendingReview}</p>}
      <ErrorText error={error} />

      <section className="space-y-2">
        <h2 className="font-semibold">Photos ({listing.photos.length}/20)</h2>
        <p className="text-xs text-slate-500">The first photo is the cover in search. Use the arrows to change the order.</p>
        <div className="flex flex-wrap gap-2">
          {listing.photos.map((p, i) => (
            <figure key={p.id} className="w-40 space-y-1 text-xs">
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={p.url} alt={`Photo ${i + 1}`} className="h-28 w-40 rounded object-cover" />
              <div className="flex justify-between">
                <button disabled={i === 0} onClick={() => movePhoto(listing.photos, i, -1)} aria-label="Move left">
                  ←
                </button>
                <span>{i === 0 ? "Cover" : `#${i + 1}`}</span>
                <button
                  onClick={() => window.confirm("Delete this photo?") && run(() => del(p.url), "Photo deleted.")}
                  className="text-red-700"
                >
                  Delete
                </button>
                <button disabled={i === listing.photos.length - 1} onClick={() => movePhoto(listing.photos, i, 1)} aria-label="Move right">
                  →
                </button>
              </div>
            </figure>
          ))}
        </div>
        <label className={`${hasPhotos ? secondaryButtonClass : buttonClass} inline-block cursor-pointer`}>
          {uploading > 0 ? `Uploading ${uploading}…` : hasPhotos ? "Add more photos" : "Add photos"}
          <input
            type="file"
            accept="image/jpeg,image/png,image/webp"
            multiple
            className="hidden"
            aria-label="Add photos"
            onChange={async (e) => {
              const files = Array.from(e.target.files ?? []);
              e.target.value = "";
              setError(null);
              for (const file of files) {
                setUploading((n) => n + 1);
                const form = new FormData();
                form.append("file", file);
                try {
                  await api(`/api/listings/${id}/photos`, { method: "POST", body: form });
                } catch (err) {
                  setError(`${file.name}: ${(err as Error).message}`);
                } finally {
                  setUploading((n) => n - 1);
                }
              }
              await load();
            }}
          />
        </label>
        <p className="text-xs text-slate-500">JPEG, PNG or WebP, up to 10 MB each, at most 20.</p>
      </section>

      <section className="space-y-2">
        <h2 className="font-semibold">Details</h2>
        <ListingForm initial={toDraft(listing)} submitLabel="Save changes" onSubmit={(input) => run(() => put(`/api/listings/${id}`, input), "Changes saved.")} />
      </section>
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}
