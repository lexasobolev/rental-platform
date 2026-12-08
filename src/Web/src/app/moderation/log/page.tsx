"use client";

import { useEffect, useState } from "react";
import { AdminTabs } from "@/components/admin/AdminTabs";
import { ErrorText } from "@/components/ui";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type AdminAction } from "@/lib/types";

const KIND: Record<AdminAction["kind"], string> = {
  BanUser: "banned user",
  UnbanUser: "unbanned user",
  DeleteListing: "deleted listing",
  RestoreListing: "restored listing",
  AddNote: "added a note to",
  DeleteNote: "deleted a note on",
};

const isListing = (kind: AdminAction["kind"]) => !kind.endsWith("User");

/** What moderators did, newest first. */
export default function AdminLogPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<AdminAction[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (user?.isModerator)
      api<AdminAction[]>("/api/moderation/log")
        .then(setItems)
        .catch((e: Error) => setError(e.message));
  }, [user]);

  if (loading) return null;
  if (!user?.isModerator) return <p className="text-sm">This page is for moderators.</p>;

  return (
    <div className="space-y-3">
      <h1 className="text-xl font-semibold">Admin</h1>
      <AdminTabs current="/moderation/log" />
      <ErrorText error={error} />
      {items.length === 0 && <p className="text-sm text-slate-600">Nothing yet.</p>}
      <ul className="divide-y divide-slate-100 rounded border border-slate-200 bg-white text-sm">
        {items.map((a) => (
          <li key={a.id} className="p-3">
            <span className="text-slate-400">{formatDateTime(a.at)}</span> · <span className="font-medium">{a.actorName}</span> {KIND[a.kind]}{" "}
            {isListing(a.kind) ? (
              <a className="text-teal-700 underline" href={`/listings/${a.targetId}`}>
                {a.subject}
              </a>
            ) : (
              <span>{a.subject}</span>
            )}
            {a.reason && <p className="text-slate-600">{a.reason}</p>}
          </li>
        ))}
      </ul>
    </div>
  );
}
