"use client";

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import { api, getTokens, post, saveTokens } from "./api";
import type { Profile } from "./types";

interface AuthState {
  user: Profile | null;
  loading: boolean;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
  reload: () => Promise<void>;
  /** Replaces the cached profile with one the server just returned (no extra request). */
  updateUser: (profile: Profile) => void;
}

const AuthContext = createContext<AuthState | null>(null);

/** Profile of the stored session, or null when signed out or the session expired. */
async function loadProfile(): Promise<Profile | null> {
  if (!getTokens()) return null;
  try {
    return await api<Profile>("/api/me");
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<Profile | null>(null);
  const [loading, setLoading] = useState(true);

  const reload = useCallback(async () => {
    setUser(await loadProfile());
    setLoading(false);
  }, []);

  useEffect(() => {
    // Restore the session stored in localStorage.
    let cancelled = false;
    void loadProfile().then((profile) => {
      if (!cancelled) {
        setUser(profile);
        setLoading(false);
      }
    });
    return () => {
      cancelled = true;
    };
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      saveTokens(await post<{ accessToken: string; refreshToken: string; expiresIn: number }>("/api/auth/login", { email, password }));
      await reload();
    },
    [reload],
  );

  const logout = useCallback(() => {
    saveTokens(null);
    setUser(null);
  }, []);

  const updateUser = useCallback((profile: Profile) => setUser(profile), []);

  const value = useMemo(() => ({ user, loading, login, logout, reload, updateUser }), [user, loading, login, logout, reload, updateUser]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside AuthProvider");
  return context;
}
