import type { Metadata } from "next";
import { Suspense } from "react";
import { fetchPublicListing } from "@/lib/server-api";
import { formatThb, label, type ListingView } from "@/lib/types";
import { ListingActions } from "./ListingActions";
import { OwnerView } from "./OwnerView";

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
      <ListingBody listing={listing} />
      <ListingActions listingId={listing.id} ownerId={listing.ownerId} />
    </article>
  );
}

function ListingBody({ listing }: { listing: ListingView }) {
  return (
    <>
      <header>
        <h1 className="text-2xl font-semibold">{listing.title}</h1>
        <p className="text-slate-600">
          {label(listing.propertyType)} · {label(listing.island)} · offered by {listing.ownerName}
        </p>
      </header>
      {listing.photos.length > 0 && (
        <div className="flex snap-x gap-2 overflow-x-auto">
          {listing.photos.map((p) => (
            // eslint-disable-next-line @next/next/no-img-element
            <img key={p.id} src={p.url} alt="" className="h-64 snap-start rounded object-cover" />
          ))}
        </div>
      )}
      <dl className="grid grid-cols-2 gap-2 rounded border border-slate-200 bg-white p-4 text-sm sm:grid-cols-4">
        <div>
          <dt className="text-slate-500">Price</dt>
          <dd className="font-semibold">{formatThb(listing.priceMonthThb)} / month</dd>
        </div>
        <div>
          <dt className="text-slate-500">Deposit</dt>
          <dd>{formatThb(listing.depositThb)}</dd>
        </div>
        <div>
          <dt className="text-slate-500">Minimum stay</dt>
          <dd>{listing.minStayMonths} month(s)</dd>
        </div>
        <div>
          <dt className="text-slate-500">Rooms</dt>
          <dd>
            {listing.bedrooms} bd / {listing.bathrooms} ba{listing.areaM2 ? ` · ${listing.areaM2} m²` : ""}
          </dd>
        </div>
      </dl>
      <ul className="flex flex-wrap gap-2 text-sm">
        {listing.amenities.map((a) => (
          <li key={a} className="rounded bg-teal-50 px-2 py-1 text-teal-800">
            {label(a)}
            {a === "Wifi" && listing.wifiSpeedMbps ? ` ${listing.wifiSpeedMbps} Mbps` : ""}
          </li>
        ))}
      </ul>
      <p className="whitespace-pre-line text-sm leading-relaxed">{listing.description}</p>
      <p className="text-sm">
        <a
          className="text-teal-700 underline"
          href={`https://www.openstreetmap.org/?mlat=${listing.latitude}&mlon=${listing.longitude}#map=16/${listing.latitude}/${listing.longitude}`}
          target="_blank"
          rel="noreferrer"
        >
          Show on the map
        </a>
      </p>
    </>
  );
}
