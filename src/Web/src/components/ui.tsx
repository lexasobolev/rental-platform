// Small presentational helpers shared by forms and pages.

export function ErrorText({ error }: { error: string | null }) {
  return error ? <p className="rounded bg-red-50 p-2 text-sm text-red-700">{error}</p> : null;
}

export function Field({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <label className="flex flex-col gap-1 text-sm">
      <span className="font-medium text-slate-700">{label}</span>
      {children}
    </label>
  );
}

export const inputClass = "rounded border border-slate-300 px-2 py-1.5 text-sm focus:border-teal-600 focus:outline-none";
export const buttonClass = "rounded bg-teal-700 px-3 py-1.5 text-sm font-medium text-white hover:bg-teal-800 disabled:opacity-50";
export const secondaryButtonClass = "rounded border border-slate-300 px-3 py-1.5 text-sm hover:bg-slate-50 disabled:opacity-50";

export function RequireSignIn() {
  return (
    <p className="text-sm">
      Please <a className="text-teal-700 underline" href="/login">sign in</a> to continue.
    </p>
  );
}
