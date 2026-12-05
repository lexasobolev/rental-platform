# ADR-004: ASP.NET Core Identity API endpoints with bearer tokens

Status: Accepted

## Context
The web app and a future mobile app need sign-up, sign-in, email confirmation and lockout.

## Decision
Use ASP.NET Core Identity (`AddIdentityApiEndpoints` / `MapIdentityApi`) in the Identity module, with Identity's bearer
tokens and refresh tokens. Every registered user can both rent and list (one account type); `Moderator` is an Identity role
granted from configuration. Google and LINE sign-in are added as external providers once client credentials exist (E2-2).

## Alternatives considered
- Separate identity server (Keycloak, Duende): more infrastructure than the MVP needs.
- Separate tenant/owner account types: users on the islands often do both; a flag adds friction without benefit.

## Consequences
+ Battle-tested password hashing, lockout and token handling with little code.
− Identity bearer tokens are opaque (Data Protection), so keys must be persisted when the API runs on several instances.
