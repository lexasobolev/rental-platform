"use client";

import { useCallback, useEffect, useState } from "react";
import { ListingForm } from "@/components/ListingForm";
import { buttonClass, ErrorText, RequireSignIn, secondaryButtonClass } from "@/components/ui";
import { api, del, post, put } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { label, type ListingView, type Photo } from "@/lib/types";

export function EditListing({ id }: { id: string }) {
  const { user, loading } = useAuth();
  const [listing, setListing] = useState<ListingView | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const load = useCallback(() => api<ListingView>(`/api/listings/${id}`).then(setListing).catch((e: Error) => setError(e.message)), [id]);

  useEffect(() => {
    if (user) void load();
  }, [user, load]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;
  if (!listing) return <ErrorText error={error} />;

  const run = async (action: () => Promise<unknown>, message?: string) => {
    setError(null);
    setNotice(null);
    try {
      await action();
      await load();
      if (message) setNotice(message);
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

  const actions: Record<string, string[]> = {
    Draft: ["publish", "archive"],
    Active: ["pause", "archive"],
    Paused: ["resume", "archive"],
    PendingReview: ["archive"],
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="mr-auto text-xl font-semibold">{listing.title}</h1>
        <span className="rounded bg-slate-100 px-2 py-1 text-sm">{label(listing.status)}</span>
        {(actions[listing.status] ?? []).map((a) => (
          <button key={a} className={a === "publish" ? buttonClass : secondaryButtonClass} onClick={() => run(() => post(`/api/listings/${id}/${a}`), a === "publish" ? "Published (or sent to review)." : undefined)}>
            {a[0].toUpperCase() + a.slice(1)}
          </button>
        ))}
        <a className="text-sm text-teal-700 underline" href={`/listings/${id}`}>
          View
        </a>
      </div>
      {listing.hiddenReason && <p className="rounded bg-red-50 p-2 text-sm text-red-700">Hidden by a moderator: {listing.hiddenReason}</p>}
      {listing.status === "PendingReview" && <p className="rounded bg-amber-50 p-2 text-sm text-amber-800">A moderator will review this listing before it appears in search.</p>}
      <ErrorText error={error} />
      {notice && <p className="text-sm text-teal-800">{notice}</p>}

      <section className="space-y-2">
        <h2 className="font-semibold">Photos ({listing.photos.length}/20)</h2>
        <div className="flex flex-wrap gap-2">
          {listing.photos.map((p, i) => (
            <figure key={p.id} className="w-36 space-y-1 text-xs">
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={p.url} alt="" className="h-24 w-36 rounded object-cover" />
              <div className="flex justify-between">
                <button disabled={i === 0} onClick={() => movePhoto(listing.photos, i, -1)}>
                  ←
                </button>
                <button onClick={() => run(() => del(p.url))}>Delete</button>
                <button disabled={i === listing.photos.length - 1} onClick={() => movePhoto(listing.photos, i, 1)}>
                  →
                </button>
              </div>
            </figure>
          ))}
        </div>
        <input
          type="file"
          accept="image/jpeg,image/png,image/webp"
          multiple
          className="text-sm"
          onChange={async (e) => {
            const files = Array.from(e.target.files ?? []);
            e.target.value = "";
            for (const file of files) {
              const form = new FormData();
              form.append("file", file);
              await run(() => api(`/api/listings/${id}/photos`, { method: "POST", body: form }));
            }
          }}
        />
        <p className="text-xs text-slate-500">JPEG, PNG or WebP, up to 10 MB each.</p>
      </section>

      <section className="space-y-2">
        <h2 className="font-semibold">Details</h2>
        <ListingForm
          initial={{
            title: listing.title,
            description: listing.description,
            propertyType: listing.propertyType,
            priceMonthThb: listing.priceMonthThb,
            depositThb: listing.depositThb,
            minStayMonths: listing.minStayMonths,
            bedrooms: listing.bedrooms,
            bathrooms: listing.bathrooms,
            areaM2: listing.areaM2,
            amenities: listing.amenities,
            wifiSpeedMbps: listing.wifiSpeedMbps,
            island: listing.island,
            latitude: listing.latitude,
            longitude: listing.longitude,
          }}
          submitLabel="Save changes"
          onSubmit={(input) => run(() => put(`/api/listings/${id}`, input), "Saved.")}
        />
      </section>
    </div>
  );
}
