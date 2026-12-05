# Messaging module

Conversations between tenants and owners, viewing requests and user notifications. Schema: `messaging`.

- One conversation per (listing, tenant). Only the two participants can read or post; others get 404.
- Spam rules (`Messaging.Domain.SpamRules`): ≤ 3 links, no identical message within a minute, ≤ 10 messages a minute.
- New messages are pushed live through SignalR (`/hubs/chat`, event `messageReceived`; implemented in the API host
  as `IRealtimePush`) and also sent as notifications.
- `INotifications` (Contracts) is the only way other modules notify users. Channels follow the user's profile
  (email, LINE). Delivery is asynchronous through an in-memory outbox: notifications queued right before a crash
  are lost — move to a database outbox before relying on them for anything critical.
- Notification texts are plain text; the email channel HTML-encodes them.
