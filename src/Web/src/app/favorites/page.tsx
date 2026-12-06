"use client";

import { useEffect, useState } from "react";
import { ListingCardView } from "@/components/ListingCardView";
import { RequireSignIn, secondaryButtonClass } from "@/components/ui";
import { api, del } from "@/lib/api";
import { useAuth } from "@/lib/auth";
import type { ListingCard } from "@/lib/types";

export default function FavoritesPage() {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<ListingCard[] | null>(null);

  useEffect(() => {
    if (user) api<ListingCard[]>("/api/favorites").then(setItems).catch(() => setItems([]));
  }, [user]);

  if (loading) return null;
  if (!user) return <RequireSignIn />;

  return (
    <div className="space-y-2">
      <h1 className="text-xl font-semibold">Saved listings</h1>
      {items?.length === 0 && <p className="text-sm text-slate-600">Nothing saved yet.</p>}
      {items?.map((l) => (
        <div key={l.id} className="flex items-center gap-2">
          <div className="grow">
            <ListingCardView listing={l} />
          </div>
          <button
            className={secondaryButtonClass}
            onClick={async () => {
              await del(`/api/favorites/${l.id}`);
              setItems(items.filter((x) => x.id !== l.id));
            }}
          >
            Remove
          </button>
        </div>
      ))}
    </div>
  );
}
