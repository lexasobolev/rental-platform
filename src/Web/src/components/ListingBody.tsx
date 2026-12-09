import { Gallery } from "@/components/Gallery";
import { MiniMapLoader } from "@/app/listings/[id]/MiniMapLoader";
import { formatDate, formatDay, formatThb, label, plural, type ListingView } from "@/lib/types";

/** The listing itself (header, photos, facts, description, map, owner). Rendered on the server for public listings and on the client for hidden ones. */
export function ListingBody({ listing }: { listing: ListingView }) {
  const utilities = [
    listing.electricityIncluded ? "electricity" : null,
    listing.waterIncluded ? "water" : null,
    listing.internetIncluded ? "internet" : null,
  ].filter(Boolean);
  const facts: [string, string][] = [
    ["Available", listing.availableFrom ? `from ${formatDay(listing.availableFrom)}` : "now"],
    ["Minimum stay", plural(listing.minStayMonths, "month")],
    ["Deposit", formatThb(listing.depositThb)],
    ["Rooms", `${listing.bedrooms} bd / ${listing.bathrooms} ba${listing.areaM2 ? ` · ${listing.areaM2} m²` : ""}`],
    ["Pets", label(listing.petPolicy)],
    ["Furnished", listing.furnished ? "Yes" : "No"],
    ["Included in rent", utilities.length ? utilities.join(", ") : "nothing — utilities extra"],
    [
      "Electricity",
      listing.electricityIncluded ? "included" : listing.electricityRateThb ? `฿${listing.electricityRateThb} per unit` : "ask the owner",
    ],
  ];

  return (
    <>
      <header className="space-y-1">
        <h1 className="text-2xl font-semibold">{listing.title}</h1>
        <p className="text-slate-600">
          {label(listing.propertyType)} · {label(listing.island)}
        </p>
        <p className="text-xl font-semibold text-teal-800">
          {formatThb(listing.priceMonthThb)} / month
          {listing.previousPriceMonthThb && (
            <span className="ml-2 text-sm font-normal text-slate-500">
              <s>{formatThb(listing.previousPriceMonthThb)}</s> <span className="rounded bg-amber-100 px-1.5 text-amber-900">price reduced</span>
            </span>
          )}
        </p>
      </header>
      <Gallery photos={listing.photos} title={listing.title} />
      <div className="grid gap-4 md:grid-cols-[2fr_1fr]">
        <div className="space-y-4">
          <dl className="grid grid-cols-2 gap-x-4 gap-y-2 rounded border border-slate-200 bg-white p-4 text-sm">
            {facts.map(([k, v]) => (
              <div key={k}>
                <dt className="text-slate-500">{k}</dt>
                <dd className="font-medium">{v}</dd>
              </div>
            ))}
          </dl>
          <ul className="flex flex-wrap gap-2 text-sm">
            {listing.amenities
              .filter((a) => a !== "PetsAllowed")
              .map((a) => (
                <li key={a} className="rounded bg-teal-50 px-2 py-1 text-teal-800">
                  {label(a)}
                  {a === "Wifi" && listing.wifiSpeedMbps ? ` ${listing.wifiSpeedMbps} Mbps` : ""}
                </li>
              ))}
          </ul>
          <p className="whitespace-pre-line text-sm leading-relaxed">{listing.description}</p>
          <MiniMapLoader lat={listing.latitude} lon={listing.longitude} approximate={listing.locationIsApproximate} />
          {listing.locationIsApproximate && <p className="text-xs text-slate-500">Approximate location. The owner shares the exact address after you agree on a viewing.</p>}
        </div>
        <aside className="h-fit space-y-1 rounded border border-slate-200 bg-white p-4 text-sm">
          <p className="font-semibold">{listing.owner.name}</p>
          <p className="text-slate-600">Member since {formatDate(listing.owner.memberSince)}</p>
          <p className="text-slate-600">{plural(listing.owner.activeListings, "active listing")}</p>
        </aside>
      </div>
    </>
  );
}
