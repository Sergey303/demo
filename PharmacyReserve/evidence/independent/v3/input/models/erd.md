# ERD и владение данными

```mermaid
erDiagram
    PHARMACY ||--o{ STOCK : содержит
    PRODUCT ||--o{ STOCK : учитывается
    STOCK ||--o{ ALLOCATION : выделяется
    INVENTORY_OPERATION ||--o{ ALLOCATION : создаёт
    RESERVATION ||--|{ RESERVATION_LINE : включает
    RESERVATION ||--|| IDEMPOTENCY_RECORD : сохраняет
    RESERVATION ||--o| PROCESSED_EVENT : выдаётся
    RESERVATION ||--o| PENDING_JOB : сверяется_P0
    RESERVATION ||--o{ AUDIT : меняется
    RESERVATION_LINE ||--o| ALLOCATION : соответствие_P0
```

| Владелец | Сущность и ключ | Ограничения и поля |
|---|---|---|
| Inventory | Pharmacy(id PK), Product(id PK) | Идентификаторы неизменяемы в демо |
| Inventory | Stock(pharmacy_id, product_id) PK | Локальные FK на аптеку/товар. on_hand, held int, I01. unit_price numeric(12,2) >= 0, version bigint |
| Inventory | Allocation(reservation_id, product_id) PK | pharmacy_id, qty, unit_price, lifecycle ACTIVE/RELEASED/COLLECTED. FK на Stock по паре. Индекс Stock pair WHERE ACTIVE. В P0 FK на ReservationLine; в P1 reservation_id внешний идентификатор, без межбазового FK |
| Inventory P1 | InventoryOperation(aggregate_id, step) PK | command_id unique, correlation_id, pharmacy_id, action или outcome, result_event_id unique. Allocation логически принадлежит шагу 1 |
| Reservations | Reservation(id UUID PK) | principal, pharmacy_id, status, created_at, confirmed_at, expires_at, terminal_at (timestamptz), version, reason, pending_action. P0 локальный FK Pharmacy. Индекс (expires_at,id) для CONFIRMED без pending_action; индекс (status,created_at,id) для pending age |
| Reservations | ReservationLine(reservation_id, product_id) PK | Локальный FK Reservation, qty, nullable price_snapshot numeric(12,2). Currency RUB. P0 локальный FK Product, P1 снимок внешнего ID |
| Reservations | IdempotencyRecord(principal,key) PK | FK reservation_id unique, payload и response body JSON, HTTP status, Location, correlation UUID |
| Reservations | ProcessedEvent(event_id UUID PK) | FK reservation_id unique, principal, expected_version и снимок ответа 200/202 с correlation |
| Reservations P0 | PendingJob(reservation_id PK/FK) | correlation_id исходного create, next_due для worker |
| Обе базы P1 | Outbox(event_id UUID PK), Inbox(peer,event_id) PK | payload JSON, (aggregate_id,step) unique на направление, outbox next_due/delivered_at/generation/attempts/quarantined; локальный индекс очереди |
| Reservations | Audit(audit_id UUID PK) | reservation_id, correlation_id, event_id, timestamp, outcome; индекс reservation_id/timestamp |

Композитное соответствие pharmacy_id в P0 обеспечивают FK и совпадение при записи. I02 и связи с подтверждением проверяются транзакционными обработчиками и read-only сверкой. Записи выделений сохраняются после release/collect. Изменение Stock посредством фикстуры соблюдает I01 и не меняет историю; строки каталога и Stock не удаляются.

## Read-only сверка SQL

Имена таблиц и колонок даны в snake_case. В P1 запросы выполняются независимо по владельцу. Для межбазовой сверки сопоставляются EXPORT по reservation_id/command_id, с повторным чтением при движении очереди.

```sql
SELECT pharmacy_id, product_id, on_hand-held AS available FROM stock;
SELECT id, CASE WHEN expires_at <= :now THEN 'EXPIRED' ELSE status END AS effective_status
FROM reservation WHERE status='CONFIRMED' AND (pending_action IS NULL OR pending_action='EXPIRE');
WITH a AS (
  SELECT pharmacy_id, product_id, sum(qty) AS active_qty
  FROM allocation WHERE lifecycle='ACTIVE' GROUP BY pharmacy_id, product_id
)
SELECT s.pharmacy_id, s.product_id, s.held, coalesce(a.active_qty, 0) AS allocated
FROM stock s LEFT JOIN a USING (pharmacy_id, product_id)
WHERE s.held <> coalesce(a.active_qty, 0) OR s.held < 0 OR s.on_hand < s.held;
SELECT reason, count(*) AS rejected_count,
       count(*)::numeric / NULLIF((SELECT count(*) FROM reservation),0) AS share
FROM reservation WHERE status='REJECTED' GROUP BY reason;
```
