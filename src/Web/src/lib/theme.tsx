"use client";

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import { put } from "./api";
import { useAuth } from "./auth";
import type { InterfaceStyle, Profile } from "./types";

const KEY = "rental.style";

interface ThemeState {
  style: InterfaceStyle;
  /** Applies at once; signed-in users also get it saved to their profile (so it follows them to other devices). */
  setStyle: (style: InterfaceStyle) => Promise<void>;
}

const ThemeContext = createContext<ThemeState>({ style: "lagoon", setStyle: async () => undefined });

const apply = (style: InterfaceStyle) => {
  document.documentElement.dataset.theme = style;
  try {
    localStorage.setItem(KEY, style);
  } catch {
    // Private mode or storage disabled: the look still applies for this visit.
  }
};

const stored = (): InterfaceStyle => {
  const fromPage = typeof document === "undefined" ? null : document.documentElement.dataset.theme;
  return fromPage === "notes" || fromPage === "nomad" ? fromPage : "lagoon";
};

export function ThemeProvider({ children }: { children: React.ReactNode }) {
  const { user, updateUser } = useAuth();
  // Read on the client only; the value drives layout choices, not server-rendered markup.
  const [style, setLocal] = useState<InterfaceStyle>("lagoon");

  useEffect(() => {
    const next = user?.interfaceStyle ?? stored();
    queueMicrotask(() => setLocal(next));
    apply(next);
  }, [user]);

  const setStyle = useCallback(
    async (next: InterfaceStyle) => {
      const previous = style;
      setLocal(next);
      apply(next);
      if (!user) return;
      try {
        // Use the profile the server returns; reloading would also reset forms that show the profile (e.g. /me).
        updateUser(await put<Profile>("/api/me/interface-style", { style: next }));
      } catch (e) {
        setLocal(previous);
        apply(previous);
        throw e;
      }
    },
    [user, style, updateUser],
  );

  const value = useMemo(() => ({ style, setStyle }), [style, setStyle]);
  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export const useTheme = () => useContext(ThemeContext);
