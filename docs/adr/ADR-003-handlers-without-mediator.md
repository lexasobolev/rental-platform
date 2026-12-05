# ADR-003: Plain command/query handlers, no mediator library

Status: Accepted

## Context
CQRS is used to keep write rules and read models separate. MediatR became commercially licensed (v13+),
and a mediator adds indirection that makes agent-written code harder to follow.

## Decision
Each use case is a small class in `<Module>.Application` (e.g. `CreateListingHandler`) with one `HandleAsync` method,
registered in DI and called directly from the endpoint. Queries read through dedicated read methods returning DTOs.

## Consequences
+ "Go to definition" from an endpoint lands on the use case; no hidden pipeline.
− Cross-cutting behaviour (logging, validation) is written explicitly where needed.
