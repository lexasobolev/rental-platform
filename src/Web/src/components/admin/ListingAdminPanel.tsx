"use client";

import { useRouter } from "next/navigation";
import { useCallback, useEffect, useState } from "react";
import { buttonClass, ErrorText, inputClass, secondaryButtonClass, Toast } from "@/components/ui";
import { api, del, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type AdminNote, type ListingView, type NoteVisibility } from "@/lib/types";

const VISIBILITY: Record<NoteVisibility, string> = {
  Internal: "Moderators only",
  Owner: "Moderators and the owner",
  Public: "Everyone (shown on the listing)",
};

/** Moderator tools on a listing page: delete/restore with a reason and notes with a chosen audience. */
export function ListingAdminPanel({ listingId, onChanged }: { listingId: string; onChanged?: () => void }) {
  const { user } = useAuth();
  const router = useRouter();
  const [listing, setListing] = useState<ListingView | null>(null);
  const [notes, setNotes] = useState<AdminNote[]>([]);
  const [reason, setReason] = useState("");
  const [text, setText] = useState("");
  const [visibility, setVisibility] = useState<NoteVisibility>("Internal");
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(
    () =>
      Promise.all([api<ListingView>(`/api/listings/${listingId}`), api<AdminNote[]>(`/api/listings/${listingId}/notes`)])
        .then(([l, n]) => {
          setListing(l);
          setNotes(n);
        })
        .catch((e: Error) => setError(e.message)),
    [listingId],
  );

  useEffect(() => {
    if (user?.isModerator) void load();
  }, [user, load]);

  if (!user?.isModerator || !listing) return null;

  /** Resolves to true only when the action succeeded, so forms are cleared only then. */
  const run = async (action: () => Promise<unknown>, done: string): Promise<boolean> => {
    if (busy) return false;
    setError(null);
    setBusy(true);
    try {
      await action();
      setToast(done);
      await load();
      // The rest of the page (public view or the hidden-listing view) must follow: deleted, restored, notes changed.
      if (onChanged) onChanged();
      else router.refresh();
      return true;
    } catch (e) {
      setError((e as Error).message);
      return false;
    } finally {
      setBusy(false);
    }
  };

  const state = listing.moderation;
  return (
    <section aria-label="Moderator tools" className="space-y-3 rounded border-2 border-dashed border-rose-300 bg-rose-50/40 p-4 text-sm">
      <h2 className="font-semibold text-rose-900">Moderator tools</h2>
      {state?.suspendedAt && <p className="text-rose-900">The owner is banned: this listing is out of search until the ban is lifted.</p>}

      {state?.deletedAt ? (
        <div className="space-y-2">
          <p className="text-rose-900">
            Deleted {formatDateTime(state.deletedAt)}: {state.deletedReason}. Visitors and the owner cannot see it.
          </p>
          <button className={buttonClass} disabled={busy} onClick={() => run(() => post(`/api/moderation/listings/${listingId}/restore`), "Listing restored.")}>
            Restore listing
          </button>
        </div>
      ) : (
        <form
          className="flex flex-wrap gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            if (!window.confirm("Delete this listing? Visitors and the owner will no longer see it. You can restore it later.")) return;
            void run(() => post(`/api/moderation/listings/${listingId}/delete`, { reason }), "Listing deleted.").then((ok) => ok && setReason(""));
          }}
        >
          <input
            className={`${inputClass} grow`}
            placeholder="Reason for deleting (required, kept in the log)"
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            maxLength={500}
            required
            aria-label="Reason for deleting"
          />
          <button className={secondaryButtonClass} disabled={busy}>
            Delete listing…
          </button>
        </form>
      )}

      <div className="space-y-2">
        <h3 className="font-medium">Notes</h3>
        {notes.length === 0 && <p className="text-slate-500">No notes yet.</p>}
        {notes.map((n) => (
          <div key={n.id} className="flex items-start gap-2 rounded bg-white p-2">
            <div className="grow">
              <p>{n.text}</p>
              <p className="text-xs text-slate-500">
                {VISIBILITY[n.visibility]} · {n.authorName} · {formatDateTime(n.createdAt)}
              </p>
            </div>
            <button
              className="text-xs text-rose-700 underline"
              aria-label={`Delete note: ${n.text.slice(0, 40)}`}
              disabled={busy}
              onClick={() => {
                if (window.confirm("Delete this note?")) void run(() => del(`/api/moderation/notes/${n.id}`), "Note deleted.");
              }}
            >
              Delete
            </button>
          </div>
        ))}
        <form
          className="space-y-2"
          onSubmit={(e) => {
            e.preventDefault();
            void run(() => post(`/api/moderation/listings/${listingId}/notes`, { text, visibility }), "Note added.").then((ok) => {
              if (!ok) return;
              setText("");
              // Back to the safest audience, so the next internal remark is not published by accident.
              setVisibility("Internal");
            });
          }}
        >
          <textarea
            className={`${inputClass} w-full`}
            rows={2}
            maxLength={1000}
            required
            placeholder="e.g. Documents checked / Please remove the phone number from the description"
            value={text}
            onChange={(e) => setText(e.target.value)}
            aria-label="Note"
          />
          <div className="flex flex-wrap items-center gap-2">
            <label className="flex items-center gap-1">
              Who sees it:
              <select className={inputClass} value={visibility} onChange={(e) => setVisibility(e.target.value as NoteVisibility)}>
                {(Object.keys(VISIBILITY) as NoteVisibility[]).map((v) => (
                  <option key={v} value={v}>
                    {VISIBILITY[v]}
                  </option>
                ))}
              </select>
            </label>
            <button className={buttonClass} disabled={busy}>
              Add note
            </button>
          </div>
        </form>
      </div>
      <ErrorText error={error} />
      <Toast message={toast} onDone={() => setToast(null)} />
    </section>
  );
}
