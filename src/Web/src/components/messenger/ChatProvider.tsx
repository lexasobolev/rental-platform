"use client";

import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from "@microsoft/signalr";
import { createContext, useCallback, useContext, useEffect, useRef, useState } from "react";
import { api, getTokens } from "@/lib/api";
import type { Conversation, Message } from "@/lib/types";

/** Server events on /hubs/chat. */
export interface ChatEvents {
  messageReceived: Message;
  messagesRead: { conversationId: string; readAt: string };
  typing: { conversationId: string };
}

type Handler<K extends keyof ChatEvents> = (payload: ChatEvents[K]) => void;

interface ChatContextValue {
  conversations: Conversation[] | null;
  reloadConversations: () => void;
  /** Clears the unread badge of a conversation locally after it was read. */
  markReadLocally: (conversationId: string) => void;
  /** Moves a conversation to the top with a new preview (own message sent). */
  touchConversation: (message: Message) => void;
  subscribe: <K extends keyof ChatEvents>(event: K, handler: Handler<K>) => () => void;
  sendTyping: (conversationId: string) => void;
}

const ChatContext = createContext<ChatContextValue | null>(null);

const TYPING_THROTTLE_MS = 3_000;

export const preview = (m: Message) => (m.photoUrl ? `📷 ${m.text || "Photo"}` : m.text);

/**
 * One SignalR connection and the conversation list for the whole messenger (list and open thread),
 * so switching conversations does not reconnect.
 */
export function ChatProvider({ children }: { children: React.ReactNode }) {
  const [conversations, setConversations] = useState<Conversation[] | null>(null);
  const connection = useRef<HubConnection | null>(null);
  const handlers = useRef(new Map<keyof ChatEvents, Set<(payload: never) => void>>());
  const lastTyping = useRef(new Map<string, number>());

  const reloadConversations = useCallback(() => {
    api<Conversation[]>("/api/conversations")
      .then(setConversations)
      .catch(() => setConversations([]));
  }, []);

  const touchConversation = useCallback((m: Message) => {
    setConversations((list) => {
      if (!list) return list;
      const current = list.find((c) => c.id === m.conversationId);
      if (!current) return list;
      return [{ ...current, lastMessage: preview(m), lastMessageAt: m.sentAt }, ...list.filter((c) => c.id !== m.conversationId)];
    });
  }, []);

  const markReadLocally = useCallback((conversationId: string) => {
    setConversations((list) => list?.map((c) => (c.id === conversationId ? { ...c, unreadCount: 0 } : c)) ?? list);
    window.dispatchEvent(new Event("rental:unread-changed"));
  }, []);

  useEffect(() => {
    reloadConversations();
    const hub = new HubConnectionBuilder()
      .withUrl("/hubs/chat", { accessTokenFactory: () => getTokens()?.accessToken ?? "" })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    const emit = (event: keyof ChatEvents) => (payload: never) => handlers.current.get(event)?.forEach((h) => h(payload));
    hub.on("messageReceived", (m: Message) => {
      setConversations((list) => {
        if (!list?.some((c) => c.id === m.conversationId)) {
          // A brand-new conversation: fetch the list to get its name and title.
          reloadConversations();
          return list;
        }
        const current = list.find((c) => c.id === m.conversationId)!;
        const updated = { ...current, lastMessage: preview(m), lastMessageAt: m.sentAt, unreadCount: current.unreadCount + 1 };
        return [updated, ...list.filter((c) => c.id !== m.conversationId)];
      });
      emit("messageReceived")(m as never);
    });
    hub.on("messagesRead", emit("messagesRead"));
    hub.on("typing", emit("typing"));
    // Reconnects can miss events; the list is cheap to reload.
    hub.onreconnected(() => reloadConversations());
    connection.current = hub;
    void hub.start().catch(() => undefined);
    return () => {
      connection.current = null;
      void hub.stop();
    };
  }, [reloadConversations]);

  const subscribe = useCallback(<K extends keyof ChatEvents>(event: K, handler: Handler<K>) => {
    const set = handlers.current.get(event) ?? new Set();
    set.add(handler as (payload: never) => void);
    handlers.current.set(event, set);
    return () => {
      set.delete(handler as (payload: never) => void);
    };
  }, []);

  const sendTyping = useCallback((conversationId: string) => {
    const now = Date.now();
    if (now - (lastTyping.current.get(conversationId) ?? 0) < TYPING_THROTTLE_MS) return;
    lastTyping.current.set(conversationId, now);
    const hub = connection.current;
    if (hub?.state === HubConnectionState.Connected) void hub.invoke("Typing", conversationId).catch(() => undefined);
  }, []);

  return (
    <ChatContext.Provider value={{ conversations, reloadConversations, markReadLocally, touchConversation, subscribe, sendTyping }}>
      {children}
    </ChatContext.Provider>
  );
}

export function useChat(): ChatContextValue {
  const value = useContext(ChatContext);
  if (!value) throw new Error("useChat must be used inside <ChatProvider>.");
  return value;
}
