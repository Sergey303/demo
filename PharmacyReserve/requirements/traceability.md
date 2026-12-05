# Матрица трассировки

Ссылки PR ведут в [use cases](use-cases.md), B и I в [правила](rules.md), N в [NFR](nfr.md). Операции HTTP — operationId из [OpenAPI](../contracts/openapi.yaml), остальные события из [протокола](../contracts/events.md). Столбец GWT ссылается на критерий, который QA использует при проектировании проверки.

| Requirement | Use case | Rule | Контракт | Сущность и инвариант | Критерий | Статус |
|---|---|---|---|---|---|---|
| R01 | PR01 | B02 | createReservation, AllocationRequested | Stock/Allocation I01,I05 | PR01 GWT | задан |
| R02 | PR02 | B02 | createReservation, AllocationResolved | Stock/Allocation I01,I02 | PR02 GWT | задан |
| R03 | PR03 | B02 | getAvailability | Stock I01,I05 | PR03 GWT | задан |
| R04 | PR04 | B02,B04 | cancelReservation, createReservation | ReservationLine I03,I06 | PR04 GWT | задан |
| R05 | PR05 | B03 | getReservation, collectReservation, SettlementRequested | Reservation/Allocation I03,I04 | PR05 GWT | задан |
| R06 | PR06 | B01,B05 | cancelReservation | Reservation I03,I07 | PR06 GWT | задан |
| R07 | PR07 | B04,B06 | createReservation, AllocationResolved | Reservation/PendingJob I05,I09 | PR07 GWT | задан |
| R08 | PR08 | B05 | collectReservation | ProcessedEvent I03,I04,I07 | PR08 GWT | задан |
| R09 | PR09 | B02,B04 | createReservation, AllocationResolved | Allocation I02,I05 | PR09 GWT | задан |
| R10 | PR10 | B02,B03 | getReservation, AllocationResolved | ReservationLine I05 | PR10 GWT | задан |
| R11 | PR11 | B03,B05 | collectReservation, cancelReservation, SettlementRequested | Reservation/Allocation I03,I04 | PR11 GWT | задан |
| R12 | PR12 | B04,B05 | createReservation, collectReservation | IdempotencyRecord/ProcessedEvent I03,I06 | PR12 GWT | задан |
| R13 | PR01, PR06, PR12 | B01,B07,N01–N06 | createReservation, getReservation | Audit I07,I08 | PR01/06/12 GWT и наблюдения N01–N06 | задан |
| R14 | PR07, PR12 | B06 | AllocationRequested/Resolved, SettlementRequested/Resolved | Inbox/Outbox I03,I09 | PR07/12 GWT | задан P1 |
| R15 | PR09 | B02,B04 | getAvailability, getReservation | Reservation I04 | PR09 GWT и альтернативный поток | задан |
| R16 | PR07 | N03,N04 | audit/метрики | Audit I08 | наблюдения N03/N04 | опционально |


## Привязка к реализации и выполнению P0

- PR01–PR12: одноимённые блоки в [http_postgres.py](../tests/http_postgres.py), с проверками публичной схемы на полученных ответах. Состояние PostgreSQL и I01–I03 проверяются внутри сценариев, дополнительные запросы — [invariants.sql](../sql/invariants.sql).
- R01/R13: [Protocol checks](../tests/protocol/Program.cs) проверяют границы и отклонения входа. R05: те же проверки подтверждают вычисление эффективного статуса на UTC-границе без БД.
- R04: API-сценарий проверяет cancel и новый ключ, предупреждение и получение согласия относятся к потребителю. R14 и раздельные границы crash/replay — критерии P1.
- Результаты статических и локальных проверок, блокеры runtime и отдельно статусы P0 находятся в [индексе доказательств](../evidence/README.md).

| Критический сценарий | Проверка реализации | Свидетельство выполнения |
|---|---|---|
| PR02 · I01/I02/I06 | Два наблюдаемых ожидания блокировки Stock; конкуренция общего ключа у одного principal и независимость ключей у разных principals | HTTP/PG — BLOCKED |
| PR05/11 · I03/I04/I07 | Точный TTL в Protocol; HTTP race; часы при SQL wait; чужие cancel/collect скрыты даже при блокировке строки | Protocol — PASS; HTTP/PG — BLOCKED |
| PR07 · I05/I08/I09 | UNKNOWN/UNAVAILABLE, рестарт с задачей, READY с подтверждением или отказом, сохранённый 202 | HTTP/PG — BLOCKED |
| PR08 · I03/I06/I07 | Replay, роль, межаптечная видимость, параллельный одинаковый eventId на разных резервах | HTTP/PG — BLOCKED |
| PR12 · I03/I06/I08 | CRASH до/после commit create, rollback рабочего expiry, сборка состояния после restart, потерянный ответ collect | HTTP/PG — BLOCKED |
| CR-01 · B03 | Один набор с 30/45 минутами после рестарта, две границы expiry и сверка hold | HTTP/PG — BLOCKED |

P0 evidence относится к одному API и одной PostgreSQL. Проверка согласия R04 остаётся у потребителя; SLO N02, внешний lint моделей и P1 runtime в показателях P0 не засчитаны.
