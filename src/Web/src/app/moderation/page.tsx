"use client";

import { useCallback, useEffect, useState } from "react";
import { AdminTabs } from "@/components/admin/AdminTabs";
import { ErrorText, inputClass, secondaryButtonClass } from "@/components/ui";
import { api, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import type { Report } from "@/lib/types";

export default function ModerationPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<Report[]>([]);
  const [notes, setNotes] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(() => api<Report[]>("/api/moderation/reports").then(setItems).catch((e: Error) => setError(e.message)), []);
  useEffect(() => {
    if (user?.isModerator) void load();
  }, [user, load]);

  if (loading) return null;
  if (!user?.isModerator) return <p className="text-sm">This page is for moderators.</p>;

  const resolve = async (id: string, action: string) => {
    setError(null);
    try {
      await post(`/api/moderation/reports/${id}/${action}`, { note: notes[id] || null });
      await load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <div className="space-y-2">
      <h1 className="text-xl font-semibold">Admin</h1>
      <AdminTabs current="/moderation" />
      <ErrorText error={error} />
      {items.length === 0 && <p className="text-sm text-slate-600">Nothing to review.</p>}
      {items.map((r) => (
        <div key={r.id} className="space-y-2 rounded border border-slate-200 bg-white p-3 text-sm">
          <div className="flex flex-wrap gap-2">
            <a className="font-medium text-teal-700 underline" href={`/listings/${r.listingId}`} target="_blank" rel="noreferrer">
              {r.listingTitle}
            </a>
            <span className="rounded bg-slate-100 px-2">{r.isAutomatic ? "Automatic check" : r.reason}</span>
            <span className="text-slate-400">{new Date(r.createdAt).toLocaleString()}</span>
          </div>
          {r.comment && <p className="text-slate-700">{r.comment}</p>}
          <div className="flex flex-wrap gap-2">
            <input
              className={`${inputClass} grow`}
              placeholder="Note for the owner (required to hide)"
              value={notes[r.id] ?? ""}
              onChange={(e) => setNotes({ ...notes, [r.id]: e.target.value })}
            />
            <button className={secondaryButtonClass} onClick={() => resolve(r.id, "hide")}>
              Hide
            </button>
            <button className={secondaryButtonClass} onClick={() => resolve(r.id, "approve")}>
              Approve
            </button>
            <button className={secondaryButtonClass} onClick={() => resolve(r.id, "dismiss")}>
              Dismiss
            </button>
          </div>
        </div>
      ))}
    </div>
  );
}
