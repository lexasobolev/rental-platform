"use client";

// Browser-side API client. Tokens are kept in localStorage (bearer auth, see ADR-004);
// an expired access token is refreshed once, transparently.

const TOKENS_KEY = "rental.tokens";

interface Tokens {
  accessToken: string;
  refreshToken: string;
  expiresAt: number;
}

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
  ) {
    super(message);
  }
}

export function getTokens(): Tokens | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = window.localStorage.getItem(TOKENS_KEY);
    return raw ? (JSON.parse(raw) as Tokens) : null;
  } catch {
    return null;
  }
}

export function saveTokens(response: { accessToken: string; refreshToken: string; expiresIn: number } | null) {
  if (response === null) {
    window.localStorage.removeItem(TOKENS_KEY);
    return;
  }
  const tokens: Tokens = {
    accessToken: response.accessToken,
    refreshToken: response.refreshToken,
    expiresAt: Date.now() + response.expiresIn * 1000,
  };
  window.localStorage.setItem(TOKENS_KEY, JSON.stringify(tokens));
}

async function refresh(tokens: Tokens): Promise<Tokens | null> {
  const response = await fetch("/api/auth/refresh", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ refreshToken: tokens.refreshToken }),
  });
  if (!response.ok) {
    saveTokens(null);
    return null;
  }
  saveTokens(await response.json());
  return getTokens();
}

/** Extracts a readable message from RFC 7807 problem details or Identity validation errors. */
async function errorMessage(response: Response): Promise<string> {
  try {
    const body = await response.json();
    if (body.errors) {
      return Object.values(body.errors as Record<string, string[]>).flat().join(" ");
    }
    return body.detail ?? body.title ?? response.statusText;
  } catch {
    return response.statusText || `HTTP ${response.status}`;
  }
}

export async function api<T = void>(path: string, init: RequestInit = {}): Promise<T> {
  let tokens = getTokens();
  if (tokens && tokens.expiresAt - Date.now() < 30_000) {
    tokens = await refresh(tokens);
  }

  const headers = new Headers(init.headers);
  if (tokens) headers.set("Authorization", `Bearer ${tokens.accessToken}`);
  if (init.body && !(init.body instanceof FormData) && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const response = await fetch(path, { ...init, headers });
  if (!response.ok) {
    const message = await errorMessage(response);
    // A banned account's tokens are refused everywhere: sign out locally so the site stops acting signed in.
    if (response.status === 403 && message.includes("blocked by a moderator")) saveTokens(null);
    throw new ApiError(response.status, message);
  }
  if (response.status === 204 || response.headers.get("Content-Length") === "0") {
    return undefined as T;
  }
  const type = response.headers.get("Content-Type") ?? "";
  return (type.includes("json") ? await response.json() : undefined) as T;
}

export const post = <T = void>(path: string, body?: unknown) =>
  api<T>(path, { method: "POST", body: body === undefined ? undefined : JSON.stringify(body) });

export const put = <T = void>(path: string, body?: unknown) =>
  api<T>(path, { method: "PUT", body: body === undefined ? undefined : JSON.stringify(body) });

export const del = (path: string) => api(path, { method: "DELETE" });
