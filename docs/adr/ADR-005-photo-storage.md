# ADR-005: Photo storage behind an interface, local disk in MVP

Status: Accepted

## Context
Listings need up to 20 photos. Production should use S3-compatible storage with a CDN.

## Decision
`IPhotoStorage` in Listings.Application; MVP implementation stores files on local disk under a configured folder and the API
streams them. Uploads are validated by size and file signature (JPEG, PNG, WebP), and stored under server-generated keys.
Resizing to thumbnails is deferred (photos are served as uploaded, the web app lazy-loads them).

## Consequences
+ No cloud account needed to run or test the MVP.
− Single-instance only; switch to an S3 implementation before scaling out. Thumbnails are a follow-up story.
