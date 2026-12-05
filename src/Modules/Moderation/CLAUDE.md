# Moderation module

Reports about listings and moderator decisions. Schema: `moderation`.

- Users report active listings (`POST /api/listings/{id}/reports`); one open report per user and listing.
- Fraud rules in Listings raise `ListingFlagged`; `ListingFlaggedSubscriber` turns it into an automatic report.
- Moderators (`Moderator` role) work the queue at `/api/moderation/reports` and decide:
  hide (note required, owner is notified), approve (publishes a listing waiting for review), dismiss.
  A hide/approve closes every open report about the same listing.
- Listing changes go through `IListingsModule` (Listings.Contracts); owner notifications through `INotifications`.
