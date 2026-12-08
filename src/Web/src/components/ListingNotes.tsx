"use client";

import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDate, type AdminNote } from "@/lib/types";

/**
 * Moderator notes for visitors and the owner: public ones for everybody, "owner" ones only for the owner.
 * Moderators see every note in the admin panel instead, so this stays empty for them.
 */
export function ListingNotes({ listingId }: { listingId: string }) {
  const { user, loading } = useAuth();
  const [notes, setNotes] = useState<AdminNote[]>([]);

  useEffect(() => {
    if (loading || user?.isModerator) return;
    api<AdminNote[]>(`/api/listings/${listingId}/notes`)
      .then(setNotes)
      .catch(() => undefined);
  }, [listingId, user, loading]);

  if (notes.length === 0) return null;
  return (
    <div className="space-y-2">
      {notes.map((n) => (
        <p
          key={n.id}
          className={`rounded border p-3 text-sm ${n.visibility === "Public" ? "border-teal-200 bg-teal-50 text-teal-900" : "border-amber-200 bg-amber-50 text-amber-900"}`}
        >
          <span className="font-medium">{n.visibility === "Public" ? "Moderator note" : "Note from a moderator (only you can see it)"}:</span>{" "}
          {n.text} <span className="text-xs opacity-70">· {formatDate(n.createdAt)}</span>
        </p>
      ))}
    </div>
  );
}
