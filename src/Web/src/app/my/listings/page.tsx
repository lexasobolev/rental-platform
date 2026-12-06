"use client";

import { useEffect, useState } from "react";
import { ListingCardView } from "@/components/ListingCardView";
import { buttonClass, RequireSignIn } from "@/components/ui";
import { api } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import type { ListingCard } from "@/lib/types";

export default function MyListingsPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<ListingCard[] | null>(null);

  useEffect(() => {
    if (user) api<ListingCard[]>("/api/listings/mine").then(setItems).catch(() => setItems([]));
  }, [user]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold">My listings</h1>
        <a className={buttonClass} href="/my/listings/new">
          New listing
        </a>
      </div>
      {items?.length === 0 && <p className="text-sm text-slate-600">You have no listings yet.</p>}
      {items?.map((l) => (
        <div key={l.id} className="flex items-center gap-2">
          <div className="grow">
            <ListingCardView listing={l} showStatus />
          </div>
          <a className="text-sm text-teal-700 underline" href={`/my/listings/${l.id}/edit`}>
            Edit
          </a>
        </div>
      ))}
    </div>
  );
}
