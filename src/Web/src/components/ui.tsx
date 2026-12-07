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

export const inputClass =
  "rounded border border-slate-300 px-2 py-1.5 text-sm focus:border-teal-600 focus:outline-none aria-[invalid=true]:border-red-500";
export const buttonClass = "rounded bg-teal-700 px-3 py-1.5 text-sm font-medium text-white hover:bg-teal-800 disabled:opacity-50";
export const secondaryButtonClass = "rounded border border-slate-300 px-3 py-1.5 text-sm hover:bg-slate-50 disabled:opacity-50";

export function RequireSignIn() {
  return (
    <p className="text-sm">
      Please <a className="text-teal-700 underline" href="/login">sign in</a> to continue.
    </p>
  );
}

/** Short-lived confirmation shown in the corner, so it is visible wherever the user scrolled. */
export function Toast({ message, onDone }: { message: string | null; onDone: () => void }) {
  if (!message) return null;
  return (
    <div role="status" className="fixed bottom-4 right-4 z-50 flex items-center gap-3 rounded bg-slate-900 px-4 py-2 text-sm text-white shadow-lg">
      {message}
      <button onClick={onDone} className="text-slate-300 hover:text-white" aria-label="Close">
        ✕
      </button>
    </div>
  );
}
