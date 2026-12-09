import type { Metadata } from "next";
import { Suspense } from "react";
import { fetchPublicListing } from "@/lib/server-api";
import { ListingBody } from "@/components/ListingBody";
import { formatThb, label } from "@/lib/types";
import { ListingActions } from "./ListingActions";
import { OwnerView } from "./OwnerView";
import { ListingAdminPanel } from "@/components/admin/ListingAdminPanel";
import { ListingNotes } from "@/components/ListingNotes";

type Props = { params: Promise<{ id: string }> };

export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const { id } = await params;
  const listing = await fetchPublicListing(id);
  if (!listing) return { title: "Listing" };
  const description = `${label(listing.propertyType)} on ${label(listing.island)}, ${listing.bedrooms} bedroom(s), ${formatThb(listing.priceMonthThb)} per month. ${listing.description.slice(0, 120)}`;
  return {
    title: listing.title,
    description,
    openGraph: { title: listing.title, description, images: listing.photos.slice(0, 1).map((p) => p.url) },
    alternates: { canonical: `/listings/${listing.id}` },
  };
}

export default function ListingPage({ params }: Props) {
  return (
    <Suspense fallback={<p className="text-sm text-slate-500">Loading listing…</p>}>
      <ListingContent params={params} />
    </Suspense>
  );
}

async function ListingContent({ params }: Props) {
  const { id } = await params;
  const listing = await fetchPublicListing(id);
  if (!listing) {
    // Drafts and paused listings are only visible to their owner, who is signed in on the client.
    return <OwnerView id={id} fallback={<p className="text-sm">This listing is not available.</p>} />;
  }

  return (
    <article className="space-y-4">
      <ListingAdminPanel listingId={listing.id} />
      <ListingNotes listingId={listing.id} />
      <ListingBody listing={listing} />
      <ListingActions listingId={listing.id} ownerId={listing.ownerId} />
    </article>
  );
}
