# Technology review (2026-12-24)
- Reuse AppForge production package runner and canonical contract scanner with generated React Query hooks. Existing demo/appforge-admin provides tested baseline; this demo is not yet tested.
- PostgreSQL + EF Core 10: use existing package path and atomic relational booking; SQLite available in preview but full production runner uses PostgreSQL. No Redis or external queue.
- PrimeReact v10: follow generated frontend dependencies; compose date chooser, buttons, form, dialog, toast, tables. Client-facing calendar can be a date selector and 60-min slots: easier than FullCalendar initially. FullCalendar Standard MIT (https://fullcalendar.io/license) optional for rich weekly owner calendar. No Premium/resource plugins.
- Cal.diy (https://cal.com/blog/cal-diy-open-source-to-closed-source) has scheduling engine but integrating an entire foreign stack instead of our generated architecture is too costly for this MVP.
- Existing demo/dotnet-outbox demonstrates durable jobs; reuse pattern, not deploy whole project. IHttpClientFactory + BackgroundService for local webhook; no paid webhook broker.
- Built-in ASP.NET Core authentication and rate limiting; test code is intentionally not live SMS. Explicit local-only demo profile; no production claims.
- No Quartz/Hangfire, Redis, Kafka, Kubernetes, full calendar sync, payments or recurrence library for MVP. Simple weekly recurrence with bounded horizon and server validation.
