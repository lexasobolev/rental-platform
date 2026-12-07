"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { buttonClass, ErrorText, inputClass, secondaryButtonClass } from "@/components/ui";
import { api, del, post, put } from "@/lib/api";
import { useAuth } from "@/lib/auth";

type Panel = "message" | "viewing" | "report" | null;

/** Contact, viewing request, save and report actions for a public listing. */
export function ListingActions({ listingId, ownerId }: { listingId: string; ownerId: string }) {
  const { user } = useAuth();
  const router = useRouter();
  const [panel, setPanel] = useState<Panel>(null);
  const [text, setText] = useState("");
  const [note, setNote] = useState("");
  const [comment, setComment] = useState("");
  const [when, setWhen] = useState("");
  const [reason, setReason] = useState("");
  const [saved, setSaved] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!user) return;
    api<{ id: string }[]>("/api/favorites")
      .then((items) => setSaved(items.some((i) => i.id === listingId)))
      .catch(() => undefined);
  }, [user, listingId]);

  if (!user) {
    return (
      <p className="text-sm">
        <a className="text-teal-700 underline" href={`/login?next=${encodeURIComponent(`/listings/${listingId}`)}`}>
          Sign in
        </a>{" "}
        to contact the owner, request a viewing or save this listing.
      </p>
    );
  }
  if (user.id === ownerId) {
    return (
      <a className={buttonClass} href={`/my/listings/${listingId}/edit`}>
        Edit your listing
      </a>
    );
  }

  // Each form keeps its own text; switching forms clears old messages.
  const open = (next: Panel) => {
    setPanel(next);
    setError(null);
    setNotice(null);
  };

  const run = async (action: () => Promise<void>) => {
    setError(null);
    try {
      await action();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <div className="space-y-3 rounded border border-slate-200 bg-white p-4">
      <div className="flex flex-wrap gap-2">
        <button className={buttonClass} onClick={() => open("message")}>
          Message the owner
        </button>
        <button className={secondaryButtonClass} onClick={() => open("viewing")}>
          Request a viewing
        </button>
        <button
          className={secondaryButtonClass}
          aria-pressed={saved}
          onClick={() =>
            run(async () => {
              if (saved) {
                await del(`/api/favorites/${listingId}`);
                setSaved(false);
              } else {
                await put(`/api/favorites/${listingId}`);
                setSaved(true);
              }
            })
          }
        >
          {saved ? "♥ Saved" : "♡ Save"}
        </button>
        <button className="text-sm text-slate-500 underline" onClick={() => open("report")}>
          Report
        </button>
      </div>
      <ErrorText error={error} />
      {notice && <p className="text-sm text-teal-800">{notice}</p>}

      {panel === "message" && (
        <form
          className="space-y-2"
          onSubmit={(e) => {
            e.preventDefault();
            void run(async () => {
              const started = await post<{ conversationId: string }>("/api/conversations", { listingId, text });
              router.push(`/messages/${started.conversationId}`);
            });
          }}
        >
          <textarea className={`${inputClass} w-full`} rows={3} maxLength={2000} value={text} onChange={(e) => setText(e.target.value)} placeholder="Hi! Is it available from… Are pets OK? What do utilities cost?" required />
          <button className={buttonClass}>Send</button>
        </form>
      )}

      {panel === "viewing" && (
        <form
          className="flex flex-wrap items-end gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            void run(async () => {
              await post("/api/viewings", { listingId, proposedAt: new Date(when).toISOString(), note: note || null });
              setNotice("Viewing requested. The owner will confirm or decline it.");
              setPanel(null);
            });
          }}
        >
          <input type="datetime-local" className={inputClass} value={when} onChange={(e) => setWhen(e.target.value)} required />
          <input className={inputClass} placeholder="Note (optional)" value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} />
          <button className={buttonClass}>Request</button>
        </form>
      )}

      {panel === "report" && (
        <form
          className="flex flex-wrap items-end gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            void run(async () => {
              await post(`/api/listings/${listingId}/reports`, { reason, comment: comment || null });
              setNotice("Thank you. A moderator will look at it.");
              setPanel(null);
            });
          }}
        >
          <select className={inputClass} value={reason} onChange={(e) => setReason(e.target.value)} required aria-label="Reason">
            <option value="">Choose a reason…</option>
            <option value="Scam">Scam or fraud</option>
            <option value="WrongInformation">Wrong information</option>
            <option value="NotAvailable">Not available</option>
            <option value="Offensive">Offensive</option>
            <option value="Other">Other</option>
          </select>
          <input className={inputClass} placeholder="Details" value={comment} onChange={(e) => setComment(e.target.value)} maxLength={1000} />
          <button className={buttonClass}>Send report</button>
        </form>
      )}
    </div>
  );
}
