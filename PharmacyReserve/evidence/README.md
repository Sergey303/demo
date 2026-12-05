> Обновление: [реальная HTTP/PostgreSQL-приёмка 13/13](../EVIDENCE.md) выполнена после записанных ниже офлайн-проверок. Newman, внешний BPMN XSD/import и UML-render остаются отдельными открытыми пунктами.

# Индекс доказательств P0

| Этап | Доказательство | Статус |
|---|---|---|
| P0.1 | [Реестр](../requirements/requirements.md), [AS-IS/TO-BE](../models/bpmn/README.md), XML и проверка ссылочной структуры | Структурные проверки выполнены. BPMN XSD и импорт в редактор открыты |
| P0.2 | [PR01–PR12](../requirements/use-cases.md), [RTM](../requirements/traceability.md), [валидация](continuation-2026-12-05.md) | Встроенные offline-проверки выполнены; полный внешний OpenAPI lint, BPMN XSD и рендер UML открыты |
| P0.3 | [Независимые spec-only раунды и решения](independent/README.md) | Три раунда, отдельно source review. Результаты исполнения в P0.4 |
| P0.4 | [Сборка, Protocol, SQL и HTTP](continuation-2026-12-05.md) | Offline-компиляция и Protocol PASS. [SQL smoke координатора](postgres-smoke-2026-12-05.md) PASS для начальной схемы, fixture и пяти запросов инвариантов на PostgreSQL 16.15 (`--network none`, каждый запрос вернул `0 rows`). P0.4 открыт |
| P0.5 | [Walkthrough](../README.md), [CR-01](../requirements/change-request.md), [команды](../tests/README.md) | Артефакты готовы; демонстрация с живыми результатами открыта через P0.4 |

[Предыдущая локальная валидация](local-validation.md) сохранена. P1 — целевая архитектура.

Локальный запуск `psql` в sandbox был заблокирован. Координатор выполнил SQL отдельно в одноразовом контейнере. Проверки API, Npgsql, транзакций приложения, HTTP, конкурентных запросов, повторных попыток, рестарта и Newman остаются открытыми. Обычные restore и сборка API заблокированы ошибкой NU1101 из-за отсутствия Npgsql 10.0.0. `OfflineBuild` выполняет только компиляцию и не может запустить сервис с базой данных.
