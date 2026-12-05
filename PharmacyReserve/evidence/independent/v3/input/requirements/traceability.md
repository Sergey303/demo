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


