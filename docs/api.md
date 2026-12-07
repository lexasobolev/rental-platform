# API

OpenAPI document: `GET /openapi/v1.json`. JSON enums are strings. Errors are RFC 7807 problem details.
Auth: `Authorization: Bearer <accessToken>` from `POST /api/auth/login`.

| Method | Route | Auth | Purpose |
| --- | --- | --- | --- |
| GET | /health | – | Liveness check |
| POST | /api/auth/register, /login, /refresh, … | – | ASP.NET Core Identity endpoints (email confirmation, password reset) |
| GET, PUT | /api/me | user | Own profile and notification settings |
| GET | /api/listings | – | Search: island, type, priceMin/Max, stayMonths, bedroomsMin, amenities, bbox, sort, page, pageSize |
| GET | /api/listings/map | – | Map pins for a bbox (max 1000) |
| GET | /api/listings/{id} | – | Listing page (non-active: owner and moderators only) |
| GET | /api/listings/{id}/photos/{photoId} | – | Photo file |
| GET | /api/listings/mine | user | Own listings in any status |
| POST | /api/listings | user | Create draft |
| PUT | /api/listings/{id} | owner | Edit |
| POST | /api/listings/{id}/publish, pause, resume, archive | owner | Lifecycle (publish may end in PendingReview) |
| POST | /api/listings/{id}/photos | owner | Upload (multipart `file`, JPEG/PNG/WebP ≤ 10 MB, max 20) |
| PUT | /api/listings/{id}/photos/order | owner | Reorder photos |
| DELETE | /api/listings/{id}/photos/{photoId} | owner | Delete photo |
| GET | /api/favorites | user | Saved active listings |
| PUT, DELETE | /api/favorites/{listingId} | user | Save / remove |
| GET, POST | /api/conversations | user | Inbox / start conversation about a listing |
| GET, POST | /api/conversations/{id}/messages | participant | History (before, take) / send |
| POST | /api/conversations/{id}/read | participant | Mark as read |
| GET, POST | /api/viewings | user | Own viewings / request a viewing |
| POST | /api/viewings/{id}/confirm, decline, cancel | owner / tenant | Decide or withdraw |
| POST | /api/listings/{id}/reports | user | Report a listing |
| GET | /api/moderation/reports?status= | moderator | Moderation queue |
| POST | /api/moderation/reports/{id}/hide, approve, dismiss | moderator | Decision (`{ "note": "…" }`) |
| WS | /hubs/chat | user | SignalR: `messageReceived` (token in `access_token` query) |
