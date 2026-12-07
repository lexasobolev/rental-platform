import "server-only";
import type { ListingView } from "./types";

const apiUrl = process.env.API_URL ?? "http://localhost:5000";

/** Public listing for server rendering (SEO). Returns null for missing or non-public listings. */
export async function fetchPublicListing(id: string): Promise<ListingView | null> {
  if (!/^[0-9a-f-]{36}$/i.test(id)) return null;
  const response = await fetch(`${apiUrl}/api/listings/${id}`, { cache: "no-store" });
  if (response.status === 404) return null;
  if (!response.ok) throw new Error(`API returned ${response.status}`);
  return (await response.json()) as ListingView;
}
