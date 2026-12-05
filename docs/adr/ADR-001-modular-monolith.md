# ADR-001: Modular monolith with Clean Architecture

Status: Accepted

## Context
One developer (PO) plus AI agents; MVP scope; strong need for clear boundaries so agents work in small, isolated areas.

## Decision
Single ASP.NET Core deployment. Each business module = Contracts / Domain / Application / Infrastructure projects,
own DB schema. Cross-module access only through Contracts. Boundaries are enforced by NetArchTest in CI.

## Alternatives considered
- Microservices: operational overhead without a team or scale that needs it.
- Single project with folders: boundaries not enforceable, agents would drift.

## Consequences
+ Agents get small, well-defined work areas; boundary violations fail CI.
+ A module can be extracted into a service later.
− More projects and some ceremony for small features.
