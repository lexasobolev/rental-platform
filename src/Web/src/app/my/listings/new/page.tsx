"use client";

import { useRouter } from "next/navigation";
import { emptyListing, ListingForm } from "@/components/ListingForm";
import { RequireSignIn } from "@/components/ui";
import { post } from "@/lib/api";
import { useAuth } from "@/lib/auth";

export default function NewListingPage() {
  const { user, loading } = useAuth();
  const router = useRouter();
  if (loading) return null;
  if (!user) return <RequireSignIn />;

  return (
    <div className="space-y-3">
      <h1 className="text-xl font-semibold">New listing</h1>
      <ol className="flex flex-wrap gap-4 text-sm">
        <li className="font-semibold text-teal-800">1. Details and location</li>
        <li className="text-slate-500">2. Photos</li>
        <li className="text-slate-500">3. Publish</li>
      </ol>
      <ListingForm
        initial={emptyListing}
        submitLabel="Continue to photos →"
        onSubmit={async (input) => {
          const created = await post<{ id: string }>("/api/listings", input);
          router.push(`/my/listings/${created.id}/edit?step=photos`);
        }}
      />
    </div>
  );
}
