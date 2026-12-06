# Web app (Next.js)

Read `AGENTS.md` first: this Next.js version differs from older docs (Cache Components, async `params`).

- Talks to the API only through same-origin rewrites (`next.config.ts`: `/api/*`, `/hubs/*` → `API_URL`).
  Never hard-code the API host in components.
- Auth: bearer tokens in localStorage (`src/lib/api.ts`, `src/lib/auth.tsx`); pages that need a user render
  `<RequireSignIn />` when signed out.
- Public listing pages are server-rendered for SEO (`src/app/listings/[id]/page.tsx`); everything else is a
  client component. Dynamic routes read `params` inside a `<Suspense>` boundary.
- Maps: MapLibre, loaded with `next/dynamic` and `ssr: false`.
- Checks: `npm --prefix src/Web run lint` and `npm --prefix src/Web run build` must pass (CI job `web`).
