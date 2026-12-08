"use client";

import { useEffect, useState } from "react";
import { api, getTokens } from "@/lib/api";
import { ListingAdminPanel } from "@/components/admin/ListingAdminPanel";
import { ListingNotes } from "@/components/ListingNotes";
import { label, type ListingView } from "@/lib/types";

/** Shows a non-public listing (draft, paused, hidden, deleted) to its owner or a moderator; others see the fallback. */
export function OwnerView({ id, fallback }: { id: string; fallback: React.ReactNode }) {
  const [listing, setListing] = useState<ListingView | null | undefined>(undefined);

  useEffect(() => {
    if (!getTokens()) {
      queueMicrotask(() => setListing(null));
      return;
    }
    api<ListingView>(`/api/listings/${id}`)
      .then(setListing)
      .catch(() => setListing(null));
  }, [id]);

  if (listing === undefined) return <p className="text-sm text-slate-500">Loading…</p>;
  if (listing === null) return <>{fallback}</>;
  return (
    <article className="space-y-3">
      <ListingAdminPanel listingId={listing.id} />
      <ListingNotes listingId={listing.id} />
      <p className="rounded bg-amber-50 p-2 text-sm text-amber-800">
        Status: {label(listing.status)}
        {listing.hiddenReason && ` — hidden by a moderator: ${listing.hiddenReason}`}
        {listing.fraudFlags.length > 0 && ` — automatic checks: ${listing.fraudFlags.join(", ")}`}
      </p>
      <h1 className="text-2xl font-semibold">{listing.title}</h1>
      <a className="text-teal-700 underline" href={`/my/listings/${listing.id}/edit`}>
        Edit listing
      </a>
    </article>
  );
}
