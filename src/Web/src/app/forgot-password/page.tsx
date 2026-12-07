"use client";

import { useState } from "react";
import { buttonClass, ErrorText, Field, inputClass } from "@/components/ui";
import { post } from "@/lib/api";

/** Password reset with ASP.NET Core Identity: request a code by email, then set a new password with it. */
export default function ForgotPasswordPage() {
  const [email, setEmail] = useState("");
  const [code, setCode] = useState("");
  const [password, setPassword] = useState("");
  const [step, setStep] = useState<"request" | "reset" | "done">("request");
  const [error, setError] = useState<string | null>(null);

  if (step === "done") {
    return (
      <div className="mx-auto max-w-sm space-y-2">
        <h1 className="text-xl font-semibold">Password changed</h1>
        <a className="text-teal-700 underline" href="/login">
          Sign in
        </a>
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
          if (step === "request") {
            await post("/api/auth/forgotPassword", { email });
            setStep("reset");
          } else {
            await post("/api/auth/resetPassword", { email, resetCode: code.trim(), newPassword: password });
            setStep("done");
          }
        } catch (err) {
          setError(step === "reset" ? `The code is wrong or expired. ${(err as Error).message}` : (err as Error).message);
        }
      }}
    >
      <h1 className="text-xl font-semibold">Reset your password</h1>
      <ErrorText error={error} />
      <Field label="Email">
        <input className={inputClass} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required disabled={step === "reset"} />
      </Field>
      {step === "reset" && (
        <>
          <p className="text-sm text-slate-600">If an account exists for this email, we sent it a reset code.</p>
          <Field label="Code from the email">
            <input className={inputClass} value={code} onChange={(e) => setCode(e.target.value)} required autoComplete="one-time-code" />
          </Field>
          <Field label="New password (at least 8 characters, with a digit)">
            <input className={inputClass} type="password" minLength={8} value={password} onChange={(e) => setPassword(e.target.value)} required autoComplete="new-password" />
          </Field>
        </>
      )}
      <button className={buttonClass}>{step === "request" ? "Send code" : "Set new password"}</button>
    </form>
  );
}
