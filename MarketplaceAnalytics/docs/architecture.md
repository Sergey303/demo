# 1. Архитектура и данные

Модульный монолит: React, ASP.NET Core, FIFO, SQLite. Границы модулей — контракты, не сеть. Сервер — источник расчётов.

```mermaid
flowchart LR
 O[Ozon Seller API] --> I[Адаптеры и импорт]
 W[Wildberries API] --> I
 I --> S[Staging и дедупликация]
 S --> M[Каталог и учёт операций]
 M --> D[(База данных)]
 D --> F[FIFO и проекции]
 F --> D
 D --> A[API аналитики]
 A --> U[React: руководитель]
 D --> E[Outbox / новые модули]
```

Импорт и outbox — целевые компоненты, пока не реализованы.

```mermaid
erDiagram
 PRODUCT ||--o{ LISTING : maps
 MARKET_ACCOUNT ||--o{ LISTING : contains
 PRODUCT ||--o{ RECEIPT_LOT : receives
 LISTING ||--o{ SALE : sells
 SALE ||--o{ ALLOCATION : consumes
 RECEIPT_LOT ||--o{ ALLOCATION : provides
 SALE ||--o{ RETURN_OP : reverses
 SALE ||--o{ FIN_OP : costs
 MARKET_ACCOUNT ||--o{ BUSINESS_OPERATION : imports
 BUSINESS_OPERATION ||--o{ RAW_EVENT : revisions
 BUSINESS_OPERATION ||--o| ACTIVE_REVISION : selects
 RETURN_OP ||--o{ RETURN_ALLOCATION : restores
 ALLOCATION ||--o{ RETURN_ALLOCATION : references
 RAW_EVENT ||--o{ FIN_OP : originates
```

SKU неизменен; listing связывает товар с аккаунтом площадки. FIFO по товару и складу; allocation хранит списания лотов. Возврат сторнирует доход и COGS, годный товар восстанавливается по исходной себестоимости, повреждённый списывается. Частичный возврат связывается с исходными allocation через return_allocation. При отсутствии идентификатора лота выбираются самые ранние ещё не возвращённые списания; проверка суммы qty по каждому allocation и принадлежности продажи выполняется транзакционно. Финоперации сохраняют связь с продажей при наличии, иначе распределяются явно по согласованному правилу (например, рекламные расходы по SKU/периоду).

Импорт Ozon/WB: адаптеры, staging, сырой payload и хеш; ключ (аккаунт, тип, внешний ID, версия). business_operation задаёт стабильный ID, active_revision выбирает ровно одну версию raw_event. В расчёт входят только активные импортированные строки; ручные строки без source_event_id учитываются отдельно. Старые версии сохраняются для аудита. Коррекция инвалидирует проекцию с ранней затронутой даты SKU+склада; новая версия переключается атомарно, при сбое сохраняется прежняя. Пересчёт использует зафиксированный набор ревизий.

Расширение: общие ID и контракты закупок, склада, финансов, интеграций; transactional outbox. AI читает разрешённые агрегаты, не проводит операции. При росте — воркеры и PostgreSQL без замены FIFO/API.

## Отличия схемы прототипа
SQLite: operations и sale_facts с индексом даты/товара/площадки. Запись атомарна; GET читает снимок через server/report.sql. Целевая схема — schema.sql. Внутри дня закупки раньше продаж; в production нужны timestamp, timezone и порядок событий.
