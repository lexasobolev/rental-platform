# ADR-006 Smart search: a language model turns text into filters

Status: accepted (PO request, 2026-12-09)

## Context
Tenants describe what they want in a sentence ("2BR with a pool near Thong Sala under 30k, with my dog, from January"),
often in Russian or Thai. The search already has precise filters (ADR-002).

## Decision
- `GET /api/listings/interpret?q=` returns ordinary search parameters plus a list of what was understood.
  The model never searches or ranks; it only fills the existing filters, so results stay explainable and cheap to compute.
- Claude is called over plain HTTP (Messages API, forced tool use with a fixed JSON schema), no SDK package.
  Model and key come from `Listings:Ai` (user-secrets / environment). The answer is validated: unknown islands,
  types, amenities and places are dropped.
- Without a key, or on any failure or timeout (8 s), keyword rules in English and Russian are used instead.
- Rate limit per IP (`RateLimits:SmartSearchPerMinute`, default 10) because each call may cost money.
  The user's text is sent to the model provider and is not logged by us.

## Consequences
- Works offline/in tests via the rules; quality improves when a key is configured.
- Semantic matching of descriptions (embeddings) is out of scope; it can be added later as a separate ranking step.
