"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { buttonClass, ErrorText, Field, inputClass } from "@/components/ui";
import { useAuth } from "@/lib/auth";

/**
 * Where to go after signing in: the page that sent the user here, but only on this site. Resolving against our own
 * origin catches tricks like "/\\evil.com" or "/%5Cevil.com", which browsers treat as another host.
 */
const nextPath = () => {
  const next = new URLSearchParams(window.location.search).get("next");
  if (!next) return "/";
  try {
    const url = new URL(next, window.location.origin);
    return url.origin === window.location.origin && next.startsWith("/") ? url.pathname + url.search + url.hash : "/";
  } catch {
    return "/";
  }
};

export default function LoginPage() {
  const { login, user, loading } = useAuth();
  const router = useRouter();

  // Someone who is already signed in has nothing to do here.
  useEffect(() => {
    if (!loading && user) router.replace(nextPath());
  }, [loading, user, router]);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  return (
    <form
      className="mx-auto max-w-sm space-y-3"
      onSubmit={async (e) => {
        e.preventDefault();
        setBusy(true);
        setError(null);
        try {
          await login(email, password);
          router.push(nextPath());
        } catch (err) {
          const message = (err as Error).message;
          // Identity returns "NotAllowed" for unconfirmed emails and "LockedOut" after 5 failed attempts.
          setError(
            message.includes("NotAllowed")
              ? "Please confirm your email first (check your inbox)."
              : message.includes("LockedOut")
                ? "This account is locked: either too many failed attempts (try again in 15 minutes) or it was blocked by a moderator."
                : "Wrong email or password.",
          );
        } finally {
          setBusy(false);
        }
      }}
    >
      <h1 className="text-xl font-semibold">Sign in</h1>
      <ErrorText error={error} />
      <Field label="Email">
        <input className={inputClass} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="email" />
      </Field>
      <Field label="Password">
        <input className={inputClass} type="password" value={password} onChange={(e) => setPassword(e.target.value)} required autoComplete="current-password" />
      </Field>
      <button className={buttonClass} disabled={busy}>
        Sign in
      </button>
      <p className="flex justify-between text-sm">
        <span>
          No account? <a className="text-teal-700 underline" href="/register">Register</a>
        </span>
        <a className="text-teal-700 underline" href="/forgot-password">
          Forgot password?
        </a>
      </p>
    </form>
  );
}
