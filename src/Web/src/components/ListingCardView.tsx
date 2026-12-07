import Link from "next/link";
import { formatDay, formatThb, label, type ListingCard } from "@/lib/types";

export function ListingCardView({ listing, showStatus = false }: { listing: ListingCard; showStatus?: boolean }) {
  return (
    <Link href={`/listings/${listing.id}`} className="flex gap-3 rounded border border-slate-200 bg-white p-2 hover:shadow">
      {listing.coverPhotoUrl ? (
        // Photos are served by the API through the same-origin rewrite; next/image optimisation is not needed for the MVP.
        // eslint-disable-next-line @next/next/no-img-element
        <img src={listing.coverPhotoUrl} alt="" className="h-24 w-32 shrink-0 rounded object-cover" loading="lazy" />
      ) : (
        <div className="h-24 w-32 shrink-0 rounded bg-slate-100" />
      )}
      <div className="min-w-0 text-sm">
        <p className="truncate font-medium">{listing.title}</p>
        <p className="text-slate-600">
          {label(listing.propertyType)} · {listing.bedrooms} bd · {label(listing.island)}
        </p>
        <p className="font-semibold text-teal-800">
          {formatThb(listing.priceMonthThb)} / month
          {listing.previousPriceMonthThb && <span className="ml-2 rounded bg-amber-100 px-1.5 text-xs font-normal text-amber-900">price reduced</span>}
        </p>
        <p className="text-xs text-slate-500">
          from {listing.minStayMonths} month{listing.minStayMonths > 1 ? "s" : ""}
          {" · "}
          {listing.availableFrom ? `free ${formatDay(listing.availableFrom)}` : "free now"}
          {listing.petPolicy === "Allowed" && " · pets OK"}
          {listing.petPolicy === "Ask" && " · pets: ask the owner"}
          {showStatus && <span className="ml-2 rounded bg-slate-100 px-1.5 py-0.5">{label(listing.status)}</span>}
        </p>
      </div>
    </Link>
  );
}
