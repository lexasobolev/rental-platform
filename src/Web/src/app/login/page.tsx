"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { buttonClass, ErrorText, Field, inputClass } from "@/components/ui";
import { useAuth } from "@/lib/auth";

export default function LoginPage() {
  const { login } = useAuth();
  const router = useRouter();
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
          // Return to the page that sent the user here (only same-site paths).
          const next = new URLSearchParams(window.location.search).get("next");
          router.push(next && next.startsWith("/") && !next.startsWith("//") ? next : "/");
        } catch (err) {
          const message = (err as Error).message;
          // Identity returns "NotAllowed" for unconfirmed emails and "LockedOut" after 5 failed attempts.
          setError(
            message.includes("NotAllowed")
              ? "Please confirm your email first (check your inbox)."
              : message.includes("LockedOut")
                ? "Too many failed attempts. Try again in 15 minutes."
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
