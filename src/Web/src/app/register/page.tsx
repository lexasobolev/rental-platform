"use client";

import { useState } from "react";
import { buttonClass, ErrorText, Field, inputClass } from "@/components/ui";
import { post } from "@/lib/api";

export default function RegisterPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState(false);

  if (done) {
    return (
      <div className="mx-auto max-w-sm space-y-2">
        <h1 className="text-xl font-semibold">Check your email</h1>
        <p className="text-sm">We sent a confirmation link to {email}. Open it, then sign in.</p>
      </div>
    );
  }

  return (
    <form
      className="mx-auto max-w-sm space-y-3"
      onSubmit={async (e) => {
        e.preventDefault();
        setError(null);
        try {
          await post("/api/auth/register", { email, password });
          setDone(true);
        } catch (err) {
          setError((err as Error).message);
        }
      }}
    >
      <h1 className="text-xl font-semibold">Create an account</h1>
      <p className="text-sm text-slate-600">One account to rent and to list your place.</p>
      <ErrorText error={error} />
      <Field label="Email">
        <input className={inputClass} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="email" />
      </Field>
      <Field label="Password (at least 8 characters, with a digit)">
        <input className={inputClass} type="password" minLength={8} value={password} onChange={(e) => setPassword(e.target.value)} required autoComplete="new-password" />
      </Field>
      <button className={buttonClass}>Register</button>
    </form>
  );
}
