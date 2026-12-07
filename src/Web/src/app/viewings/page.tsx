"use client";

import { useCallback, useEffect, useState } from "react";
import { ErrorText, RequireSignIn, secondaryButtonClass } from "@/components/ui";
import { api, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type Viewing } from "@/lib/types";

export default function ViewingsPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<Viewing[]>([]);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(() => api<Viewing[]>("/api/viewings").then(setItems).catch((e: Error) => setError(e.message)), []);
  useEffect(() => {
    if (user) void load();
  }, [user, load]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;

  const decide = async (id: string, decision: string) => {
    setError(null);
    try {
      await post(`/api/viewings/${id}/${decision}`);
      await load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <div className="space-y-2">
      <h1 className="text-xl font-semibold">Viewings</h1>
      <ErrorText error={error} />
      {items.length === 0 && <p className="text-sm text-slate-600">No viewings yet.</p>}
      {items.map((v) => {
        const iAmOwner = v.ownerId === user.id;
        return (
          <div key={v.id} className="flex flex-wrap items-center gap-2 rounded border border-slate-200 bg-white p-3 text-sm">
            <a className="font-medium text-teal-700 underline" href={`/listings/${v.listingId}`}>
              {v.listingTitle}
            </a>
            <span>{formatDateTime(v.proposedAt)}</span>
            <span className="rounded bg-slate-100 px-2">{v.status}</span>
            <span className="text-slate-500">{iAmOwner ? "A tenant wants to visit your place" : "Your viewing request"}</span>
            {v.note && <span className="text-slate-600">“{v.note}”</span>}
            <span className="ml-auto flex gap-2">
              {iAmOwner && v.status === "Pending" && (
                <>
                  <button className={secondaryButtonClass} onClick={() => decide(v.id, "confirm")}>
                    Confirm
                  </button>
                  <button className={secondaryButtonClass} onClick={() => decide(v.id, "decline")}>
                    Decline
                  </button>
                </>
              )}
              {!iAmOwner && (v.status === "Pending" || v.status === "Confirmed") && (
                <button className={secondaryButtonClass} onClick={() => window.confirm("Cancel this viewing?") && decide(v.id, "cancel")}>
                  Cancel
                </button>
              )}
            </span>
          </div>
        );
      })}
    </div>
  );
}
