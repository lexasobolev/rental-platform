import { Suspense } from "react";
import { MessengerShell } from "@/components/messenger/MessengerShell";

export default function MessagesLayout({ children }: { children: React.ReactNode }) {
  return (
    <Suspense fallback={<p className="text-sm text-slate-500">Loading…</p>}>
      <MessengerShell>{children}</MessengerShell>
    </Suspense>
  );
}
