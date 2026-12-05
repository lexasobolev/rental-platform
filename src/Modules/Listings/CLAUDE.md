# Listings module

Owns listings (rental offers), their photos and amenities. Schema: `listings`.

- Public surface for other modules: `Listings.Contracts` only.
- Domain rules live in `Listing` (factory methods return `Result<T>`, no exceptions for validation).
- Prices are monthly, THB, `decimal(12,2)`. Location (PostGIS) arrives with story E3-1 — see the ADR the architect writes.
- Status flow: Draft → PendingReview → Active → Paused → Archived.
