# Changelog

## Unreleased
- E1: .NET 10, per-module migrations, integration tests on PostgreSQL, CI quality gate.
- E2-1, E2-3: registration with email confirmation, sign-in with lockout, profile, moderator role.
- E3-1, E3-2, E3-3: listings with validation, photos, lifecycle, owner-only changes.
- E4-1, E4-2: search with filters, map pins, favorites.
- E5-1, E5-2, E5-3: messaging with live updates, viewing requests, email/LINE notifications.
- E6-1, E6-2: reports, moderation queue, automatic fraud flags.
- E8-1: Next.js web app.

## Not in the MVP yet
- E2-2: Google and LINE sign-in (needs OAuth client credentials).
- Photo thumbnails (photos are served as uploaded, ADR-005).
- E7: AI description generation and natural-language search.
- Durable notification outbox (in-memory today).
