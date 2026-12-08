"use client";

import { useCallback, useEffect, useState } from "react";
import { AdminTabs } from "@/components/admin/AdminTabs";
import { buttonClass, ErrorText, inputClass, secondaryButtonClass, Toast } from "@/components/ui";
import { api, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDate, formatDateTime, type Account } from "@/lib/types";

/** Find accounts by email or name; ban (with a reason) or unban. */
export default function AdminUsersPage() {
  const { user, loading } = useAuth();
  const [query, setQuery] = useState("");
  const [items, setItems] = useState<Account[]>([]);
  const [banning, setBanning] = useState<string | null>(null);
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const search = useCallback(
    (q: string) =>
      api<Account[]>(`/api/moderation/users${q.trim() ? `?query=${encodeURIComponent(q.trim())}` : ""}`)
        .then(setItems)
        .catch((e: Error) => setError(e.message)),
    [],
  );

  useEffect(() => {
    if (user?.isModerator) void search("");
  }, [user, search]);

  if (loading) return null;
  if (!user?.isModerator) return <p className="text-sm">This page is for moderators.</p>;

  const act = async (action: () => Promise<unknown>, done: string) => {
    if (busy) return;
    setError(null);
    setBusy(true);
    try {
      await action();
      setBanning(null);
      setReason("");
      setToast(done);
      await search(query);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-3">
      <h1 className="text-xl font-semibold">Admin</h1>
      <AdminTabs current="/moderation/users" />
      <form
        className="flex gap-2"
        onSubmit={(e) => {
          e.preventDefault();
          void search(query);
        }}
      >
        <input
          className={`${inputClass} grow`}
          placeholder="Email or name"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          aria-label="Search users"
        />
        <button className={buttonClass}>Search</button>
      </form>
      <ErrorText error={error} />
      {items.length === 0 && <p className="text-sm text-slate-600">No users found.</p>}
      <ul className="space-y-2">
        {items.map((a) => (
          <li key={a.id} className="space-y-2 rounded border border-slate-200 bg-white p-3 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-medium">{a.displayName}</span>
              <span className="text-slate-600">{a.email}</span>
              <span className="text-xs text-slate-400">since {formatDate(a.createdAt)}</span>
              {a.isModerator && <span className="rounded bg-slate-100 px-2 text-xs">moderator</span>}
              {a.bannedAt && (
                <span className="rounded bg-rose-100 px-2 text-xs text-rose-900">
                  banned {formatDateTime(a.bannedAt)}: {a.banReason}
                </span>
              )}
              <span className="ml-auto">
                {a.bannedAt ? (
                  <button
                    className={secondaryButtonClass}
                    disabled={busy}
                    onClick={() => act(() => post(`/api/moderation/users/${a.id}/unban`), `${a.displayName} can sign in again.`)}
                  >
                    Unban
                  </button>
                ) : (
                  !a.isModerator && (
                    <button className={secondaryButtonClass} onClick={() => setBanning(banning === a.id ? null : a.id)}>
                      Ban…
                    </button>
                  )
                )}
              </span>
            </div>
            {banning === a.id && (
              <form
                className="flex flex-wrap gap-2 rounded bg-rose-50 p-2"
                onSubmit={(e) => {
                  e.preventDefault();
                  void act(() => post(`/api/moderation/users/${a.id}/ban`, { reason }), `${a.displayName} is banned; their listings are hidden.`);
                }}
              >
                <input
                  className={`${inputClass} grow`}
                  required
                  maxLength={500}
                  placeholder="Reason (required, kept in the log)"
                  value={reason}
                  onChange={(e) => setReason(e.target.value)}
                  aria-label="Reason for the ban"
                />
                <button className={buttonClass} disabled={busy}>
                  Ban user
                </button>
                <button type="button" className={secondaryButtonClass} onClick={() => setBanning(null)}>
                  Cancel
                </button>
                <p className="w-full text-xs text-rose-900">
                  They will be signed out, cannot sign in, and all their listings leave search until you unban them.
                </p>
              </form>
            )}
          </li>
        ))}
      </ul>
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}
