# ADR-002: MVP search and map on plain PostgreSQL

Status: Accepted

## Context
The MVP needs filtered listing search and "search in the visible map area" for ~10,000 listings on two islands.
Meilisearch and PostGIS were planned, but each adds infrastructure to run, back up and test.

## Decision
Store latitude/longitude as numeric columns and search with SQL filters and B-tree indexes:
the map viewport is a bounding box, which is two range conditions. Text search is out of MVP scope.

## Alternatives considered
- PostGIS geography + GiST index: needed for radius/polygon queries, not for a viewport.
- Meilisearch: typo-tolerant full-text search; valuable once free-text search is a requirement.

## Consequences
+ One database, no extra extensions; tests run on a stock PostgreSQL image.
− Radius search ("within 2 km of the beach") and full-text search need a follow-up ADR (PostGIS / Meilisearch).
