"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { buttonClass, ErrorText, inputClass, RequireSignIn, secondaryButtonClass, Toast } from "@/components/ui";
import { api, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type Viewing } from "@/lib/types";

type Decision = "confirm" | "decline" | "cancel";

/** What happens after each decision, told to the person who made it. */
const DONE: Record<Decision, string> = {
  confirm: "Viewing confirmed. The tenant has been notified.",
  decline: "Viewing declined. The tenant has been notified.",
  cancel: "Viewing cancelled. The other side has been notified.",
};

/** Declining or cancelling cannot be undone, so it asks first and offers to say why. */
interface Pending {
  id: string;
  decision: Exclude<Decision, "confirm">;
}

export default function ViewingsPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<Viewing[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [pending, setPending] = useState<Pending | null>(null);
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);

  const load = useCallback(() => api<Viewing[]>("/api/viewings").then(setItems).catch((e: Error) => setError(e.message)), []);
  useEffect(() => {
    if (user) void load();
  }, [user, load]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;

  const decide = async (id: string, decision: Decision, text?: string) => {
    setError(null);
    setBusy(true);
    try {
      await post(`/api/viewings/${id}/${decision}`, text?.trim() ? { message: text.trim() } : undefined);
      setPending(null);
      setMessage("");
      setToast(DONE[decision]);
      await load();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const ask = (id: string, decision: Pending["decision"]) => {
    setMessage("");
    setPending({ id, decision });
  };

  return (
    <div className="space-y-2">
      <h1 className="text-xl font-semibold">Viewings</h1>
      <ErrorText error={error} />
      {items.length === 0 && <p className="text-sm text-slate-600">No viewings yet.</p>}
      {items.map((v) => {
        const iAmOwner = v.ownerId === user.id;
        const canCancel = iAmOwner ? v.status === "Confirmed" : v.status === "Pending" || v.status === "Confirmed";
        const open = pending?.id === v.id ? pending : null;
        return (
          <div key={v.id} className="space-y-2 rounded border border-slate-200 bg-white p-3 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <Link className="font-medium text-teal-700 underline" href={`/listings/${v.listingId}`}>
                {v.listingTitle}
              </Link>
              <span>{formatDateTime(v.proposedAt)}</span>
              <span className="rounded bg-slate-100 px-2">{v.status}</span>
              <span className="text-slate-600">
                {iAmOwner ? `${v.otherUserName} wants to visit` : `Owner: ${v.otherUserName}`}
              </span>
              {v.note && <span className="text-slate-600">“{v.note}”</span>}
              <span className="ml-auto flex gap-2">
                {v.conversationId && (
                  <Link className={secondaryButtonClass} href={`/messages/${v.conversationId}`}>
                    Message
                  </Link>
                )}
                {iAmOwner && v.status === "Pending" && (
                  <>
                    <button className={secondaryButtonClass} disabled={busy} onClick={() => decide(v.id, "confirm")}>
                      Confirm
                    </button>
                    <button className={secondaryButtonClass} disabled={busy} onClick={() => ask(v.id, "decline")}>
                      Decline…
                    </button>
                  </>
                )}
                {canCancel && (
                  <button className={secondaryButtonClass} disabled={busy} onClick={() => ask(v.id, "cancel")}>
                    Cancel…
                  </button>
                )}
              </span>
            </div>
            {open && (
              <form
                className="space-y-2 rounded bg-slate-50 p-2"
                onSubmit={(e) => {
                  e.preventDefault();
                  void decide(v.id, open.decision, message);
                }}
              >
                <label className="block">
                  <span className="text-slate-700">
                    {open.decision === "decline" ? "Decline this viewing?" : "Cancel this viewing?"} This cannot be undone. Message to{" "}
                    {v.otherUserName} (optional, sent to your conversation):
                  </span>
                  <textarea
                    className={`${inputClass} mt-1 w-full`}
                    rows={2}
                    maxLength={2000}
                    value={message}
                    onChange={(e) => setMessage(e.target.value)}
                    placeholder={open.decision === "decline" ? "e.g. It is only free from 15 January. How about another date?" : "e.g. Sorry, something came up."}
                  />
                </label>
                <div className="flex gap-2">
                  <button className={buttonClass} disabled={busy}>
                    {open.decision === "decline" ? "Decline viewing" : "Cancel viewing"}
                  </button>
                  <button type="button" className={secondaryButtonClass} onClick={() => setPending(null)}>
                    Keep it
                  </button>
                </div>
              </form>
            )}
          </div>
        );
      })}
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}
