"use client";

import { useState } from "react";
import { buttonClass, ErrorText, inputClass } from "@/components/ui";
import { api } from "@/lib/api";

/** What GET /api/listings/interpret returns: filters in the search API's own names. */
export interface InterpretedSearch {
  parameters: {
    island: string | null;
    type: string | null;
    priceMin: number | null;
    priceMax: number | null;
    stayMonths: number | null;
    bedroomsMin: number | null;
    amenities: string | null;
    bbox: string | null;
    pets: boolean | null;
    moveIn: string | null;
  };
  source: "ai" | "rules";
  understood: string[];
}

const EXAMPLES = ["2 bedroom house with a pool near Thong Sala under 30k, with my dog, from January", "Студия на Самуи с видом на море до 20 тыс"];

/** Free-text search: the server turns the sentence into filters; the page applies them and shows what was understood. */
export function SmartSearch({ onApply }: { onApply: (search: InterpretedSearch) => void }) {
  const [text, setText] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [last, setLast] = useState<InterpretedSearch | null>(null);

  const run = async (q: string) => {
    if (busy || !q.trim()) return;
    setBusy(true);
    setError(null);
    try {
      const result = await api<InterpretedSearch>(`/api/listings/interpret?q=${encodeURIComponent(q.trim())}`);
      setLast(result);
      onApply(result);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-2 rounded border border-teal-200 bg-teal-50/50 p-3 text-sm">
      <form
        className="flex gap-2"
        onSubmit={(e) => {
          e.preventDefault();
          void run(text);
        }}
      >
        <input
          className={`${inputClass} grow`}
          value={text}
          onChange={(e) => setText(e.target.value)}
          maxLength={300}
          placeholder="Describe what you need, in any language…"
          aria-label="Describe what you are looking for"
        />
        <button className={buttonClass} disabled={busy}>
          {busy ? "Thinking…" : "✨ Find"}
        </button>
      </form>
      {last ? (
        <p className="text-slate-700">
          {last.understood.length ? "Understood: " : "Nothing specific recognised — try naming a place, price or number of bedrooms."}
          {last.understood.map((u) => (
            <span key={u} className="mr-1 inline-block rounded bg-white px-2 py-0.5 text-xs shadow-sm">
              {u}
            </span>
          ))}
          <span className="text-xs text-slate-400">{last.source === "ai" ? "· by AI" : "· by keywords"} · adjust the filters below if needed</span>
        </p>
      ) : (
        <p className="text-xs text-slate-500">
          e.g.{" "}
          {EXAMPLES.map((ex, i) => (
            <button
              key={ex}
              type="button"
              className="mr-2 text-left text-teal-700 underline"
              onClick={() => {
                setText(ex);
                void run(ex);
              }}
            >
              {i === 0 ? "“" : ""}
              {ex}
              {i === 0 ? "”" : ""}
            </button>
          ))}
        </p>
      )}
      <ErrorText error={error} />
    </div>
  );
}
