"use client";

import { useCallback, useEffect, useState } from "react";
import { ListingAdminPanel } from "@/components/admin/ListingAdminPanel";
import { ListingBody } from "@/components/ListingBody";
import { ListingNotes } from "@/components/ListingNotes";
import { api, getTokens } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, label, type ListingView } from "@/lib/types";

/**
 * A listing visitors cannot see (draft, paused, hidden, deleted, owner banned), shown in full to its owner or a moderator;
 * everyone else gets the fallback. Reloads when the signed-in user changes or a moderator acts on it.
 */
export function OwnerView({ id, fallback }: { id: string; fallback: React.ReactNode }) {
  const { user, loading } = useAuth();
  const [listing, setListing] = useState<ListingView | null | undefined>(undefined);

  const load = useCallback(() => {
    if (!getTokens()) {
      queueMicrotask(() => setListing(null));
      return;
    }
    api<ListingView>(`/api/listings/${id}`)
      .then(setListing)
      .catch(() => setListing(null));
  }, [id]);

  useEffect(() => {
    if (!loading) load();
  }, [load, loading, user]);

  if (listing === undefined) return <p className="text-sm text-slate-500">Loading…</p>;
  if (listing === null) return <>{fallback}</>;

  const isOwner = user?.id === listing.ownerId;
  const m = listing.moderation;
  const why = [
    m?.deletedAt && `deleted by a moderator ${formatDateTime(m.deletedAt)}: ${m.deletedReason}`,
    m?.suspendedAt && "the owner is banned",
    listing.hiddenReason && `hidden by a moderator: ${listing.hiddenReason}`,
    listing.fraudFlags.length > 0 && `automatic checks: ${listing.fraudFlags.join(", ")}`,
  ].filter(Boolean);

  return (
    <article className="space-y-4">
      <ListingAdminPanel listingId={listing.id} onChanged={load} />
      <ListingNotes listingId={listing.id} />
      <p className="rounded bg-amber-50 p-2 text-sm text-amber-800">
        Not visible to tenants. Status: {label(listing.status)}
        {why.length > 0 && ` — ${why.join("; ")}`}
        {isOwner && (
          <a className="ml-2 text-teal-700 underline" href={`/my/listings/${listing.id}/edit`}>
            Edit listing
          </a>
        )}
      </p>
      <ListingBody listing={listing} />
    </article>
  );
}
