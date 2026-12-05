import { Suspense } from "react";
import { EditListing } from "./EditListing";

export default function EditListingPage({ params }: { params: Promise<{ id: string }> }) {
  return (
    <Suspense fallback={<p className="text-sm text-slate-500">Loading…</p>}>
      <EditListingLoader params={params} />
    </Suspense>
  );
}

async function EditListingLoader({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <EditListing id={id} />;
}
