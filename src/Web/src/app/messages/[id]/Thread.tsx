"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { useChat } from "@/components/messenger/ChatProvider";
import { buttonClass, ErrorText, inputClass, secondaryButtonClass } from "@/components/ui";
import { api, post } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import { formatDateTime, type Message } from "@/lib/types";

const TYPING_VISIBLE_MS = 4_000;

/** One conversation inside the messenger: history, live messages, photos, read marks and "typing…". */
export function Thread({ id }: { id: string }) {
  const { user } = useAuth();
  const { conversations, markReadLocally, touchConversation, subscribe, sendTyping } = useChat();
  const [messages, setMessages] = useState<Message[]>([]);
  const [text, setText] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [sending, setSending] = useState(false);
  // Each "typing" event bumps the counter; the effect below hides the hint a few seconds after the last one.
  const [typingEvents, setTypingEvents] = useState(0);
  const [typing, setTyping] = useState(false);
  const bottom = useRef<HTMLDivElement>(null);
  const fileInput = useRef<HTMLInputElement>(null);
  const about = conversations?.find((c) => c.id === id) ?? null;

  useEffect(() => {
    let cancelled = false;
    api<Message[]>(`/api/conversations/${id}/messages`)
      .then((m) => {
        if (cancelled) return;
        setMessages([...m].reverse());
        return post(`/api/conversations/${id}/read`).then(() => markReadLocally(id));
      })
      .catch((e: Error) => setError(e.message));

    const offMessage = subscribe("messageReceived", (m) => {
      if (m.conversationId !== id) return;
      setMessages((current) => (current.some((x) => x.id === m.id) ? current : [...current, m]));
      setTyping(false);
      void post(`/api/conversations/${id}/read`).then(() => markReadLocally(id));
    });
    const offRead = subscribe("messagesRead", (e) => {
      if (e.conversationId !== id) return;
      setMessages((current) => current.map((m) => (m.senderId === user?.id && !m.readAt ? { ...m, readAt: e.readAt } : m)));
    });
    const offTyping = subscribe("typing", (e) => {
      if (e.conversationId !== id) return;
      setTyping(true);
      setTypingEvents((n) => n + 1);
    });
    return () => {
      cancelled = true;
      offMessage();
      offRead();
      offTyping();
    };
  }, [id, user?.id, subscribe, markReadLocally]);

  useEffect(() => {
    if (typingEvents === 0) return;
    const timer = window.setTimeout(() => setTyping(false), TYPING_VISIBLE_MS);
    return () => window.clearTimeout(timer);
  }, [typingEvents]);

  // Braces matter: newer browsers return a Promise from scrollIntoView, and an effect may only return a cleanup function.
  useEffect(() => {
    bottom.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages]);

  useEffect(() => {
    if (about) document.title = `${about.otherUserName} · ${about.listingTitle} — Island Rentals`;
  }, [about]);

  if (!user) return null;

  const added = (sent: Message) => {
    setMessages((current) => (current.some((x) => x.id === sent.id) ? current : [...current, sent]));
    touchConversation(sent);
    setText("");
  };

  // One request at a time, so a double click or Enter cannot send twice.
  const send = async (action: () => Promise<Message>) => {
    if (sending) return;
    setError(null);
    setSending(true);
    try {
      added(await action());
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setSending(false);
    }
  };

  const sendPhoto = (file: File) =>
    send(() => {
      const form = new FormData();
      form.append("file", file);
      if (text.trim()) form.append("caption", text.trim());
      return api<Message>(`/api/conversations/${id}/photos`, { method: "POST", body: form });
    });

  const lastOwn = [...messages].reverse().find((m) => m.senderId === user.id);

  return (
    <>
      <header className="flex items-center gap-3 border-b border-slate-200 px-3 py-2">
        <Link href="/messages" className="-ml-2 px-3 py-2 text-xl text-teal-700 md:hidden" aria-label="All conversations">
          ←
        </Link>
        {about ? (
          <div className="min-w-0">
            <p className="truncate font-semibold">
              {about.otherUserName} <span className="font-normal text-slate-500">· {about.iAmOwner ? "tenant" : "owner"}</span>
            </p>
            <Link href={`/listings/${about.listingId}`} className="block truncate text-sm text-teal-700 underline">
              {about.listingTitle}
            </Link>
          </div>
        ) : (
          <p className="text-sm text-slate-500">Conversation</p>
        )}
      </header>

      <div className="min-h-0 flex-1 space-y-2 overflow-y-auto p-3">
        {messages.map((m) => {
          const mine = m.senderId === user.id;
          return (
            <div key={m.id} className={mine ? "text-right" : ""}>
              <div className={`inline-block max-w-[80%] rounded px-3 py-2 text-left text-sm ${mine ? "bg-teal-700 text-white" : "bg-slate-100"}`}>
                {m.photoUrl && (
                  <a href={m.photoUrl} target="_blank" rel="noreferrer">
                    {/* eslint-disable-next-line @next/next/no-img-element */}
                    <img
                      src={m.photoUrl}
                      alt={m.text || "Photo"}
                      className="mb-1 max-h-64 rounded"
                      // The photo's height is unknown until it loads; scroll again so the newest message stays in view.
                      onLoad={() => bottom.current?.scrollIntoView()}
                    />
                  </a>
                )}
                {m.text && <p className="whitespace-pre-line">{m.text}</p>}
              </div>
              <p className="text-xs text-slate-400">
                {mine ? "You" : (about?.otherUserName ?? "")} · {formatDateTime(m.sentAt)}
                {mine && m.id === lastOwn?.id && <span className="ml-1">{m.readAt ? "· ✓✓ Read" : "· ✓ Sent"}</span>}
              </p>
            </div>
          );
        })}
        {messages.length === 0 && !error && <p className="text-sm text-slate-500">No messages yet.</p>}
        <div ref={bottom} />
      </div>

      <div className="border-t border-slate-200 p-2">
        <p className="h-4 text-xs text-slate-500" aria-live="polite">
          {typing ? `${about?.otherUserName ?? "They"} is typing…` : ""}
        </p>
        <ErrorText error={error} />
        <form
          className="flex gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            void send(() => post<Message>(`/api/conversations/${id}/messages`, { text }));
          }}
        >
          <button
            type="button"
            className={secondaryButtonClass}
            disabled={sending}
            aria-label="Send a photo"
            title="Send a photo (the text becomes its caption)"
            onClick={() => fileInput.current?.click()}
          >
            📷
          </button>
          <input
            ref={fileInput}
            type="file"
            accept="image/jpeg,image/png,image/webp"
            className="hidden"
            onChange={(e) => {
              const file = e.target.files?.[0];
              e.target.value = "";
              if (file) void sendPhoto(file);
            }}
          />
          <input
            className={`${inputClass} grow`}
            value={text}
            onChange={(e) => {
              setText(e.target.value);
              sendTyping(id);
            }}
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
    </>
  );
}
