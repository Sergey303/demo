# Independent QA interpretation · Round 2 · P0

Contract review from the frozen input packet. These are acceptance oracles and open specification questions. Implementation behavior remains unverified.

## Public error precedence and replay

1. Missing or invalid bearer → 401 with `WWW-Authenticate: Bearer`. Valid credential with the wrong role → 403. These win even against bad correlation, oversized or malformed body, a hidden target, or an already consumed key/event. Correlation still appears in the response, with a fresh UUID for a missing or invalid input header.
2. After role, invalid correlation → 400 before body processing, with a fresh UUID. Body over 16,384 bytes → 413. At or below the limit, nonempty create/collect with unsupported media type → 415 before JSON parsing. Any nonempty cancel body within the limit → 400 even with unsupported media type. Apply strict envelope and field validation, including closed properties, forbidden query extras and invalid/duplicate inputs → 400. All responses carry no-store and correlation. Error body uses the matching response UUID, branch code, and standard status title.
3. For valid GET/cancel/collect, missing or hidden reservation → identical 404 contract before revealing any state, version, or event history. The reservation is visible to its buyer or the clerk assigned to its pharmacy for GET, to its buyer for cancel, and to that clerk for collect. Availability is open to both demo roles across pharmacies.
4. Valid create first checks the key scoped to the authenticated principal. Equivalent payload → replay original status, body, Location and correlation, even after expiry or adapter changes. A different valid payload → 409 IDEMPOTENCY_MISMATCH even if its catalog IDs would produce 404 as a new request. Invalid fields still fail before replay. A new key validates catalog before consulting the adapter. Unknown pharmacy or product → 404. A known pair without Stock has availability zero. The same literal key for another principal has an independent namespace.
5. READY success → 201 CONFIRMED. READY shortage → 409 INSUFFICIENT_STOCK with reservation ID and Location, GET REJECTED, no partial hold. UNKNOWN → durable 202 PENDING. These original outcomes are persisted. A 400/401/403/404/503 cannot consume the key. Race equivalent submissions on independent connections and require one effect with the same original response on both. A reused-key mismatch must leave the original record intact.

Sources [B01–B04, B07](input/requirements/rules.md), [public contract](input/contracts/openapi.yaml), [ADR-01](input/architecture/adr.md).

## P0 cancel and collect decision table

These rows assume a visible target and valid input. Collect rows describe a new event ID. For a previously accepted event ID, exact equality of normalized event ID and (principal, reservation ID, expectedVersion) wins before TTL/state/version and returns the original 200 snapshot and correlation. Any other use of that accepted ID against a visible target is EVENT_MISMATCH. A failed collect does not record its event ID. Cancel retry observes the current snapshot and uses the retry request's resolved correlation.

| State at decision | Cancel | Collect with new event ID |
|---|---|---|
| CONFIRMED, strictly before TTL | 200 CANCELLED, release | Matching version → 200 COLLECTED, decrement onHand and held. Different valid version → 409 STALE_VERSION |
| CONFIRMED, at or after TTL | 409 RESERVATION_EXPIRED | 409 RESERVATION_EXPIRED even with stale version |
| EXPIRED, release committed | 409 RESERVATION_EXPIRED | 409 RESERVATION_EXPIRED even with stale version |
| CANCELLED | 200 current CANCELLED, unchanged version | 409 STATE_CONFLICT even with stale version |
| COLLECTED | 409 STATE_CONFLICT | 409 STATE_CONFLICT even with stale version |
| REJECTED or PENDING | 409 STATE_CONFLICT | 409 STATE_CONFLICT even with stale version |

REQUESTED is transaction-internal. P0 has synchronous terminal commits and no public P1 pending action to create an ACTION_IN_PROGRESS case. Use a fresh event ID after successful collect to distinguish state conflict from exact replay and event mismatch. An accepted collect ID reused for another visible reservation fails mismatch, and reuse against a hidden reservation fails access first. In an otherwise eligible reservation, a valid-but-stale collect followed by a corrected version with that same ID can succeed.

Sources [B03, B05–B06](input/requirements/rules.md), [PR05–PR08, PR11](input/requirements/use-cases.md), [ADR-01](input/architecture/adr.md).

## Time and concurrency

- Business time is UTC in milliseconds. Confirmation sets expiry from one decision time plus the baseline 1,800 seconds. A PENDING reserve delayed before confirmation uses confirmation time. Check the millisecond before expiry, equality, and a UTC date rollover. CR-01 is proposed and keeps the baseline at 1,800 seconds.
- Sample time once under the exclusive reservation lock for each decision. To expose early sampling, hold the row in a disposable SQL session at expiry minus 1 ms, observe the API actively waiting for its row lock, advance the TEST clock to expiry, then release. Collect must return expiry with no write. Apply the same reasoning to cancel. A request that timed out while waiting supplies no result for this oracle.
- GET uses a consistent row/time view. At equality and before the expiry pass, it projects EXPIRED with original version, historical confirmation/price data, and null terminalAt while Stock stays held. After release, expiry is durable with populated terminalAt and one increment. GET and failed commands never perform release or bump the version.
- Race cancel, collect and expiry independently. When decision times are before TTL, either valid HTTP action may win, expiry has no effect, and the other HTTP action sees the winner's terminal state. At equality, both new HTTP actions return expiry regardless of lock order, and the expiry pass releases once. For the one-unit fixture, CANCELLED/EXPIRED leave onHand 5 and held 0, COLLECTED leaves 4 and 0. The collected unit was already held, so availability is unchanged by collection. Check durable state, allocation status, stock and version together.

Sources [B02–B06 and I01–I06](input/requirements/rules.md), [PR05 and PR11](input/requirements/use-cases.md), [TEST row-lock procedure](input/contracts/test-control.md), [CR-01](input/requirements/change-request.md).

## Normalization

- Compare mathematical JSON values exactly. For qty, `1`, `1.0` and `1e0` are equivalent and replay with the original key. Exercise 1/100 boundaries and numeric values such as `1.00000000000000000001` that round to an integer in binary floating point but remain invalid. Fractions, zero, out-of-range values, numeric strings and booleans are invalid. For expectedVersion, use OpenAPI's integer bounds 1–2,147,483,647 and the same mathematical interpretation for comparison and accepted event replay.
- Reject duplicate JSON members, including members with equivalent decoded names, and duplicate product IDs even with different valid quantities. Require 1–20 distinct lines, with ASCII productId sorting in the normalized create payload. Field order, line order and correlation do not change the fingerprint. Use syntactically valid unknown IDs for parser ceiling coverage. A valid 20-line envelope can reach a catalog 404 in the baseline fixture, while 21 lines fail validation.
- UUIDs use the public hyphenated pattern, normalize case on comparison and emit lowercase, including on replay. Catalog IDs obey their uppercase pattern. A changed quantity with an old key is a mismatch even after cancelling the old reservation.

Sources [B02, B04, B07](input/requirements/rules.md), [OpenAPI schemas](input/contracts/openapi.yaml), [TEST fixture and line-count guidance](input/contracts/test-control.md).

## Worker and fault oracles

- TEST starts and restarts with background workers stopped. Drive a manual pending/expiry pass independently. Each pass freezes its candidate selection at start, caps at 100, preserves TTL eligibility and orders by nextDue/ID. Attempted counts selected candidates, including those losing eligibility under lock. Manual ticks ignore retry/sweep intervals. Check pending after observing UNKNOWN/UNAVAILABLE deferral, then change adapter to READY and drive it through the same atomic allocator. Verify no Stock effects, version bump or audit on deferral. READY either confirms the complete hold or rejects without a partial hold, and consumes the job in the same commit. The original create response remains 202.
- UNAVAILABLE for new create means established rollback and 503. Verify neither key nor reservation survives, then reuse the same key after READY. A lost/unknown commit cannot be reported as a known 503 unless non-acceptance was established. Replay or repeat after reconnect is the observable recovery for unknown commit.
- For each covered mutation, BEFORE_CRASH means response is lost, hit survives, and all effects of that attempt roll back. AFTER_CRASH or AFTER DROP_RESPONSE means commit survives with the one-shot hit. DROP_RESPONSE on a worker stops that pass after the applicable commit. Verify recovery on the same DB and clock. Create and collect replay original result only when a durable result exists. Cancel recovers by repetition or GET. Pending and expiry recover by another tick with zero additional stock effect after successful commit. Fault checks must distinguish the relevant attempted business transition from a no-op/deferral.
- Assert one audit per durable decision, with the collect's client event ID, a new event ID for pending advancement with original create correlation, and fresh event ID and correlation for expiry. No replay, denial, polling or duplicate delivery should create a second decision audit. Read-only DB observations can cross-check invariant state.

Sources [B04, B06–B07](input/requirements/rules.md), [N03–N05](input/requirements/nfr.md), [PR07, PR12](input/requirements/use-cases.md), [ADR-01](input/architecture/adr.md), [TEST contract](input/contracts/test-control.md).

## Residual ambiguities

| Severity | Question and acceptance treatment |
|---|---|
| Medium | B07 specifies correlation before body, role before input, and the order of body errors. It does not give an explicit total order between malformed path/query/idempotency header and over-limit or unsupported-media bodies, or rules for repeated singleton headers. Use the stated ordering for pairwise cases it covers and avoid asserting an exact winner for remaining combinations until clarified. |
| Low | ExpectedVersion uses OpenAPI integer semantics. B02 names alternate numeric forms expressly for qty only. Apply OpenAPI's mathematical integer interpretation to expectedVersion as above and make that assumption visible in strict replay checks. |
| Low | TEST specifies nextDue/ID ordering and preserves TTL eligibility. It leaves the mapping from expiry deadline to nextDue and exact ordering of mixed retry timestamps implicit. Verify caps, finite progress and deterministic behavior where the due ordering is observable. Avoid requiring an undocumented scan order. |
| Low | TEST accepts a UUID target for faults, but a brand-new create's ID is server-assigned. Use a null target in an isolated fixture for first create and explicit IDs for existing reserves. |

The packet defines the P0 terminal, access and stock acceptance outcomes with no unresolved blocking ambiguity. The medium item limits compound malformed-request coverage.
