"use client";

import { useEffect, useState } from "react";
import { RequireSignIn } from "@/components/ui";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type Conversation } from "@/lib/types";

export default function InboxPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<Conversation[] | null>(null);

  useEffect(() => {
    if (user) api<Conversation[]>("/api/conversations").then(setItems).catch(() => setItems([]));
  }, [user]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;

  return (
    <div className="space-y-2">
      <h1 className="text-xl font-semibold">Messages</h1>
      {items?.length === 0 && <p className="text-sm text-slate-600">No conversations yet.</p>}
      {items?.map((c) => (
        <a key={c.id} href={`/messages/${c.id}`} className="block rounded border border-slate-200 bg-white p-3 text-sm hover:shadow">
          <div className="flex justify-between">
            <span className="font-medium">
              {c.otherUserName} · {c.listingTitle}
            </span>
            {c.unreadCount > 0 && <span className="rounded-full bg-teal-700 px-2 text-xs text-white">{c.unreadCount}</span>}
          </div>
          <p className="truncate text-slate-600">{c.lastMessage}</p>
          <p className="text-xs text-slate-400">{c.iAmOwner ? "About your listing" : "Your enquiry"} · {formatDateTime(c.lastMessageAt)}</p>
        </a>
      ))}
    </div>
  );
}
