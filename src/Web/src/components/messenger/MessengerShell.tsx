"use client";

import Link from "next/link";
import { useSelectedLayoutSegment } from "next/navigation";
import { RequireSignIn } from "@/components/ui";
import { useAuth } from "@/lib/auth";
import { formatDateTime } from "@/lib/types";
import { ChatProvider, useChat } from "./ChatProvider";

/** Two panes on wide screens (conversations | open thread); on phones only one of them is shown. */
export function MessengerShell({ children }: { children: React.ReactNode }) {
  const { user, loading } = useAuth();
  if (loading) return null;
  if (!user) return <RequireSignIn />;
  return (
    <ChatProvider>
      <Panes>{children}</Panes>
    </ChatProvider>
  );
}

function Panes({ children }: { children: React.ReactNode }) {
  const selected = useSelectedLayoutSegment();
  return (
    <div className="grid h-[calc(100vh-9rem)] min-h-[28rem] grid-cols-1 overflow-hidden rounded border border-slate-200 bg-white md:grid-cols-[18rem_1fr]">
      <aside className={`${selected ? "hidden md:block" : "block"} overflow-y-auto border-r border-slate-200`}>
        <ConversationList selected={selected} />
      </aside>
      <section className={`${selected ? "flex" : "hidden md:flex"} min-h-0 flex-col`}>{children}</section>
    </div>
  );
}

function ConversationList({ selected }: { selected: string | null }) {
  const { conversations } = useChat();
  if (conversations === null) return <p className="p-3 text-sm text-slate-500">Loading…</p>;
  if (conversations.length === 0) {
    return <p className="p-3 text-sm text-slate-600">No conversations yet. Write to an owner from a listing page.</p>;
  }
  return (
    <nav aria-label="Conversations">
      <h1 className="border-b border-slate-200 px-3 py-2 font-semibold">Messages</h1>
      {conversations.map((c) => (
        <Link
          key={c.id}
          href={`/messages/${c.id}`}
          aria-current={c.id === selected ? "page" : undefined}
          className={`block border-b border-slate-100 px-3 py-2 text-sm hover:bg-slate-50 ${c.id === selected ? "bg-teal-50" : ""}`}
        >
          <div className="flex items-center justify-between gap-2">
            <span className={`truncate ${c.unreadCount > 0 ? "font-semibold" : "font-medium"}`}>{c.otherUserName}</span>
            {c.unreadCount > 0 && (
              <span aria-label="unread messages" className="rounded-full bg-teal-700 px-2 text-xs text-white">
                {c.unreadCount}
              </span>
            )}
          </div>
          <p className="truncate text-xs text-slate-500">{c.listingTitle}</p>
          <p className="truncate text-slate-600">{c.lastMessage}</p>
          <p className="text-xs text-slate-400">{formatDateTime(c.lastMessageAt)}</p>
        </Link>
      ))}
    </nav>
  );
}
