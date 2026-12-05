"use client";

import Link from "next/link";
import { useAuth } from "@/lib/auth";

export function Header() {
  const { user, loading, logout } = useAuth();
  return (
    <header className="border-b border-slate-200 bg-white">
      <nav className="mx-auto flex max-w-6xl flex-wrap items-center gap-4 px-4 py-3 text-sm">
        <Link href="/" className="mr-auto text-lg font-semibold text-teal-700">
          Island Rentals
        </Link>
        {loading ? null : user ? (
          <>
            <Link href="/favorites">Saved</Link>
            <Link href="/messages">Messages</Link>
            <Link href="/viewings">Viewings</Link>
            <Link href="/my/listings">My listings</Link>
            {user.isModerator && <Link href="/moderation">Moderation</Link>}
            <Link href="/me" className="font-medium">
              {user.displayName}
            </Link>
            <button onClick={logout} className="text-slate-500 hover:text-slate-900">
              Sign out
            </button>
          </>
        ) : (
          <>
            <Link href="/login">Sign in</Link>
            <Link href="/register" className="rounded bg-teal-700 px-3 py-1.5 text-white">
              Register
            </Link>
          </>
        )}
      </nav>
    </header>
  );
}
