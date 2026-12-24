# Handwritten API plan (not canonical output)
Actual route/DTO/status metadata will be scanned from compiled C# into canonical JSON by AppForge. This document is an input plan, not a parallel handwritten client contract.

| Method | Route | Access | Result |
|---|---|---|---|
| POST | /api/auth/request-code | public, rate-limited | challenge id |
| POST | /api/auth/verify-code | public, rate-limited | authenticated session |
| POST | /api/auth/logout | authenticated | no content |
| GET | /api/me | account | identity + owned business |
| POST | /api/business | account | business + slug |
| GET | /api/business/schedule | owner | rules + time zone |
| PUT | /api/business/schedule | owner | validated rules |
| GET | /api/calendar/{slug} | public | business / time zone, availability |
| POST | /api/calendar/{slug}/bookings | verified account | confirmation |
| GET | /api/me/bookings | verified account | own upcoming/past records |
| POST | /api/me/bookings/{id}/cancel | booking owner | cancelled booking |
| GET | /api/business/bookings | business owner | roster, minimal contact data |

Booking command: slotId only; identity from session, capacity from locked database.
409 for full/closed slot; 404/403 for unrelated resources; validation errors 400. Explicit ApiFeature/route/response/auth metadata per generator.
UI screens: business registration/schedule/share, public booking, client cabinet; internal generated diagnostic admin.
