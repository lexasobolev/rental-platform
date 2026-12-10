"use client";

import { useEffect, useState } from "react";
import { StylePicker } from "@/components/StylePicker";
import { buttonClass, ErrorText, Field, inputClass, RequireSignIn } from "@/components/ui";
import { put } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import type { Profile } from "@/lib/types";

export default function ProfilePage() {
  const { user, loading, reload } = useAuth();
  const [form, setForm] = useState<Profile | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);

  useEffect(() => {
    // Fill the form once; later profile updates (e.g. choosing a site look) must not wipe unsaved edits.
    if (user) queueMicrotask(() => setForm((current) => current ?? user));
  }, [user]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;
  if (!form) return null;

  const set = (patch: Partial<Profile>) => {
    setForm({ ...form, ...patch });
    setSaved(false);
  };

  return (
    <div className="mx-auto max-w-2xl space-y-8">
      <StylePicker />
      <form
        className="mx-auto max-w-md space-y-3"
        onSubmit={async (e) => {
          e.preventDefault();
          setError(null);
          try {
            await put("/api/me", {
              displayName: form.displayName,
              phone: form.phone || null,
              preferredLanguage: form.preferredLanguage,
              emailNotifications: form.emailNotifications,
              lineNotifications: form.lineNotifications,
              lineUserId: form.lineUserId || null,
            });
            await reload();
            setSaved(true);
          } catch (err) {
            setError((err as Error).message);
          }
        }}
      >
        <h1 className="text-xl font-semibold">Your profile</h1>
        <p className="text-sm text-slate-600">{user.email}</p>
        <ErrorText error={error} />
        <Field label="Display name (shown to owners and tenants)">
          <input className={inputClass} value={form.displayName} onChange={(e) => set({ displayName: e.target.value })} />
        </Field>
        <Field label="Phone (international format, private)">
          <input className={inputClass} value={form.phone ?? ""} placeholder="+66812345678" onChange={(e) => set({ phone: e.target.value })} />
        </Field>
        <Field label="Language">
          <select className={inputClass} value={form.preferredLanguage} onChange={(e) => set({ preferredLanguage: e.target.value as Profile["preferredLanguage"] })}>
            <option value="en">English</option>
            <option value="ru">Русский</option>
            <option value="th">ไทย</option>
          </select>
        </Field>
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" aria-label="Email notifications" checked={form.emailNotifications} onChange={(e) => set({ emailNotifications: e.target.checked })} />
          Email notifications
        </label>
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" aria-label="LINE notifications" checked={form.lineNotifications} onChange={(e) => set({ lineNotifications: e.target.checked })} />
          LINE notifications
        </label>
        {form.lineNotifications && (
          <Field label="LINE user id (from the LINE app: Settings → Profile → ID)">
            <input className={inputClass} value={form.lineUserId ?? ""} onChange={(e) => set({ lineUserId: e.target.value })} />
          </Field>
        )}
        <button className={buttonClass}>Save</button>
        {saved && <p className="text-sm text-teal-800">Saved.</p>}
      </form>
    </div>
  );
}
