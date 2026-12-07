"use client";

import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { buttonClass, ErrorText, inputClass, RequireSignIn } from "@/components/ui";
import { api, getTokens, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type Conversation, type Message } from "@/lib/types";

/** A conversation; new messages from the other side arrive live over SignalR. The header says who and which listing. */
export function Thread({ id }: { id: string }) {
  const { user, loading } = useAuth();
  const [messages, setMessages] = useState<Message[]>([]);
  const [text, setText] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [sending, setSending] = useState(false);
  const [about, setAbout] = useState<Conversation | null>(null);
  const bottom = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!user) return;
    api<Message[]>(`/api/conversations/${id}/messages`)
      .then((m) => setMessages([...m].reverse()))
      .then(() => post(`/api/conversations/${id}/read`))
      .then(() => window.dispatchEvent(new Event("rental:unread-changed")))
      .catch((e: Error) => setError(e.message));
    // The inbox already has the other person's name and the listing title; no extra endpoint needed.
    api<Conversation[]>("/api/conversations")
      .then((all) => setAbout(all.find((c) => c.id === id) ?? null))
      .catch(() => undefined);

    const connection = new HubConnectionBuilder()
      .withUrl("/hubs/chat", { accessTokenFactory: () => getTokens()?.accessToken ?? "" })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    connection.on("messageReceived", (m: Message) => {
      if (m.conversationId !== id) return;
      setMessages((current) => (current.some((x) => x.id === m.id) ? current : [...current, m]));
      void post(`/api/conversations/${id}/read`);
    });
    void connection.start().catch(() => undefined);
    return () => {
      void connection.stop();
    };
  }, [user, id]);

  // Braces matter: newer browsers return a Promise from scrollIntoView, and an effect may only return a cleanup function.
  useEffect(() => {
    bottom.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages]);

  useEffect(() => {
    if (about) document.title = `${about.otherUserName} · ${about.listingTitle} — Island Rentals`;
  }, [about]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;

  return (
    <div className="mx-auto max-w-2xl space-y-3">
      <Link href="/messages" className="text-sm text-teal-700 underline">
        ← All messages
      </Link>
      {about && (
        <div className="rounded border border-slate-200 bg-white p-3">
          <p className="font-semibold">
            {about.otherUserName} <span className="font-normal text-slate-500">· {about.iAmOwner ? "tenant" : "owner"}</span>
          </p>
          <Link href={`/listings/${about.listingId}`} className="text-sm text-teal-700 underline">
            {about.listingTitle}
          </Link>
        </div>
      )}
      <div className="h-[60vh] space-y-2 overflow-y-auto rounded border border-slate-200 bg-white p-3">
        {messages.map((m) => (
          <div key={m.id} className={m.senderId === user.id ? "text-right" : ""}>
            <p className={`inline-block max-w-[80%] whitespace-pre-line rounded px-3 py-2 text-sm ${m.senderId === user.id ? "bg-teal-700 text-white" : "bg-slate-100"}`}>
              {m.text}
            </p>
            <p className="text-xs text-slate-400">
              {m.senderId === user.id ? "You" : (about?.otherUserName ?? "")} · {formatDateTime(m.sentAt)}
            </p>
          </div>
        ))}
        <div ref={bottom} />
      </div>
      <ErrorText error={error} />
      <form
        className="flex gap-2"
        onSubmit={async (e) => {
          e.preventDefault();
          // A double click or Enter while the first request is in flight must not send the message twice.
          if (sending) return;
          setError(null);
          setSending(true);
          try {
            const sent = await post<Message>(`/api/conversations/${id}/messages`, { text });
            setMessages((current) => (current.some((x) => x.id === sent.id) ? current : [...current, sent]));
            setText("");
          } catch (err) {
            setError((err as Error).message);
          } finally {
            setSending(false);
          }
        }}
      >
        <input
          className={`${inputClass} grow`}
          value={text}
          onChange={(e) => setText(e.target.value)}
          maxLength={2000}
          required
          placeholder="Write a message…"
          aria-label="Message"
        />
        <button className={buttonClass} disabled={sending}>
          {sending ? "Sending…" : "Send"}
        </button>
      </form>
    </div>
  );
}
