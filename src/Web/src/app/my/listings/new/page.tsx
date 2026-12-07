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
      <p className="text-sm text-slate-600">It is saved as a draft. Add photos and publish on the next step.</p>
      <ListingForm
        initial={emptyListing}
        submitLabel="Save draft"
        onSubmit={async (input) => {
          const created = await post<{ id: string }>("/api/listings", input);
          router.push(`/my/listings/${created.id}/edit`);
        }}
      />
    </div>
  );
}
