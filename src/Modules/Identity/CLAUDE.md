# Identity module

Accounts, sign-in, profiles and roles (ADR-004). Schema: `identity`.

- Built on ASP.NET Core Identity API endpoints (`/api/auth/*`): register, login (bearer + refresh tokens),
  email confirmation, password reset. Lockout: 5 failed attempts → 15 minutes.
- `/api/me` returns and updates only the caller's profile. There is no endpoint that returns another user's
  email or phone; other modules get display names and notification settings via `IUserDirectory` (Contracts).
- Profile validation lives in `Identity.Domain.Profile`.
- Moderators: `Identity:ModeratorEmails` in configuration; the role is granted on startup.
