"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import type { Conversation, Viewing } from "@/lib/types";

const REFRESH_MS = 30_000;

interface Counts {
  unread: number;
  /** Viewing requests waiting for this user's answer as an owner. */
  toAnswer: number;
}

const loadCounts = async (userId: string): Promise<Counts> => {
  const [conversations, viewings] = await Promise.all([api<Conversation[]>("/api/conversations"), api<Viewing[]>("/api/viewings")]);
  return {
    unread: conversations.reduce((sum, c) => sum + c.unreadCount, 0),
    toAnswer: viewings.filter((v) => v.ownerId === userId && v.status === "Pending").length,
  };
};

function Badge({ count, label }: { count: number; label: string }) {
  if (count === 0) return null;
  return (
    <span aria-label={label} className="ml-1 rounded-full bg-teal-700 px-1.5 text-xs font-medium text-white">
      {count}
    </span>
  );
}

export function Header() {
  const { user, loading, logout } = useAuth();
  const router = useRouter();
  const [counts, setCounts] = useState<Counts>({ unread: 0, toAnswer: 0 });

  // Polling is enough for badges; the open conversation itself updates live. Pages that change the
  // counts (reading a thread) fire "rental:unread-changed" so the badge does not wait for the next poll.
  useEffect(() => {
    if (!user) return;
    const refresh = () => {
      loadCounts(user.id)
        .then(setCounts)
        .catch(() => undefined);
    };
    refresh();
    const timer = window.setInterval(refresh, REFRESH_MS);
    window.addEventListener("rental:unread-changed", refresh);
    return () => {
      window.clearInterval(timer);
      window.removeEventListener("rental:unread-changed", refresh);
    };
  }, [user]);

  // Come back to the same page after signing in (but not to the sign-in pages themselves). The address is read at
  // click time: usePathname() here would force every page using the header into dynamic rendering.
  const signIn = (e: React.MouseEvent) => {
    e.preventDefault();
    const here = window.location.pathname + window.location.search;
    const skip = ["/login", "/register", "/forgot-password"].includes(window.location.pathname);
    router.push(skip || here === "/" ? "/login" : `/login?next=${encodeURIComponent(here)}`);
  };

  return (
    <header className="site-header border-b border-slate-200 bg-white">
      <nav className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3 text-sm">
        <Link href="/" className="site-logo mr-auto text-lg font-semibold text-teal-700">
          Island Rentals
        </Link>
        {loading ? null : user ? (
          <>
            <Link href="/favorites">Saved</Link>
            <Link href="/messages">
              Messages
              <Badge count={counts.unread} label="unread messages" />
            </Link>
            <Link href="/viewings">
              Viewings
              <Badge count={counts.toAnswer} label="viewing requests to answer" />
            </Link>
            <Link href="/my/listings">My listings</Link>
            {user.isModerator && <Link href="/moderation">Admin</Link>}
            <Link href="/me" className="font-medium">
              {user.displayName}
            </Link>
            <button onClick={logout} className="text-slate-500 hover:text-slate-900">
              Sign out
            </button>
          </>
        ) : (
          <>
            <Link href="/login" onClick={signIn}>
              Sign in
            </Link>
            <Link href="/register" className="rounded bg-teal-700 px-3 py-1.5 text-white">
              Register
            </Link>
          </>
        )}
      </nav>
    </header>
  );
}
