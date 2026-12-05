# Pharmacy Reserve · аналитическая спецификация 1.0

Синтетический процесс резервирования в аптеке: аналитическая спецификация, независимо проверенные сценарии и исполняемый ASP.NET Core/PostgreSQL reference API. [План](IMPLEMENTATION_PLAN.md).

**Проверено 5 декабря 2026:** реальная сборка с Npgsql 10.0.0 и PR01–PR12 + CR-01 на disposable PostgreSQL 16 — 13/13, включая конкурентное выделение, идемпотентность, TTL, отказ и рестарт. [Доказательства и ограничения](EVIDENCE.md). Postman Collection подготовлена, отдельный запуск Newman не подтверждён; P1 — целевая архитектура, не реализованный распределённый сервис.

| Задача | Материалы |
|---|---|
| Понять процесс | [Границы и реестр](requirements/requirements.md) · [BPMN AS-IS и TO-BE](models/bpmn/README.md) |
| Реализовать поведение | [Правила и состояния](requirements/rules.md) · [ADR P0/P1](architecture/adr.md) · [C4](architecture/c4.md) · [ERD](models/erd.md) |
| Реализовать интерфейсы | [OpenAPI 3.1](contracts/openapi.yaml) · [Сообщения](contracts/events.md) · [Внутренний тестовый интерфейс](contracts/test-control.md) |
| Спроектировать проверки | [PR01–12](requirements/use-cases.md) · [RTM](requirements/traceability.md) · [UML](models/uml/) |
| Эксплуатация и изменение | [NFR](requirements/nfr.md) · [CR-01](requirements/change-request.md) |

P0 и P1 — две конфигурации проектируемой системы. При расхождении детализации HTTP задаёт OpenAPI, бизнес-переходы задают правила и ADR, межсервисный протокол задают контракты сообщений. Независимые интерпретации и проверка исходников сохранены. Актуальная приёмка указана в EVIDENCE.md; старые проверки сохранены в индексе. GWT в use cases — критерии требований.

## P0 reference и доказательства

- [Исходник ASP.NET Core](reference-api/) · [PostgreSQL migration и fixture](sql/) · [Запуск проверок](tests/README.md)
- [Независимые раунды и проверка кода](evidence/independent/README.md) · [Индекс доказательств P0.1–P0.5](evidence/README.md)

## Walkthrough за три минуты

1. Сравните ручное обещание в [AS-IS](models/bpmn/as-is.svg) с подтверждением только после выделения в [TO-BE](models/bpmn/to-be.svg). Пунктир к Inventory показывает обмен P1; P0 использует одну транзакцию PostgreSQL.
2. Проследите PR02, PR07 и PR11 в [критериях приёмки](requirements/use-cases.md). Последняя единица даёт один 201 и один 409. Неизвестный результат локального fake даёт 202 без hold. На границе expiresAt новую выдачу отклоняют, а release проводится один раз.
3. Сопоставьте эти исходы с [OpenAPI](contracts/openapi.yaml) и [HTTP/SQL suite](tests/http_postgres.py). PR02 ждёт два реальных SQL lock wait; PR11 продвигает часы, пока выдача ждёт блокировку. [Индекс](evidence/README.md) показывает, историю приёмки; актуальный результат HTTP/SQL приведён в EVIDENCE.md.
4. Откройте [CR-01](requirements/change-request.md) и посмотрите, как перезапуск с новым TTL меняет дедлайн только для новых подтверждений. P1 остаётся проектом раздельных сервисов и БД с отдельными критериями сходимости.
