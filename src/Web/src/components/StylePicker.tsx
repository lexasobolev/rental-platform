"use client";

import { useState } from "react";
import { ErrorText } from "@/components/ui";
import { useTheme } from "@/lib/theme";
import { INTERFACE_STYLES } from "@/lib/types";

/** Profile setting: which of the three looks the site uses. Applies immediately and is saved to the account. */
export function StylePicker() {
  const { style, setStyle } = useTheme();
  const [error, setError] = useState<string | null>(null);

  return (
    <fieldset className="space-y-2">
      <legend className="mb-1 text-sm font-medium">Site look</legend>
      <div className="grid gap-2 sm:grid-cols-3">
        {INTERFACE_STYLES.map((s) => (
          <label
            key={s.value}
            className={`flex cursor-pointer flex-col gap-2 rounded border-2 bg-white p-3 text-sm ${s.value === style ? "border-teal-700" : "border-slate-200"}`}
          >
            <span className="flex items-center gap-2">
              <input
                type="radio"
                name="interface-style"
                value={s.value}
                checked={s.value === style}
                onChange={() => {
                  setError(null);
                  setStyle(s.value).catch((e: Error) => setError(e.message));
                }}
              />
              <span className="font-semibold">{s.name}</span>
            </span>
            <span className="flex gap-1" aria-hidden="true">
              {s.swatches.map((c) => (
                <span key={c} className="h-5 w-8 rounded border border-slate-200" style={{ background: c }} />
              ))}
            </span>
            <span className="text-slate-600">{s.description}</span>
          </label>
        ))}
      </div>
      <ErrorText error={error} />
    </fieldset>
  );
}
