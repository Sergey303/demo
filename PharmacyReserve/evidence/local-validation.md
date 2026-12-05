# Локальная валидация P0 · 2026-12-05 UTC

Рабочая копия без рабочего Git-репозитория. SHA-256 плана совпал с хешем при начале работы. Среда: .NET SDK 10.0.112, Python 3.12.14, XMLStarlet 1.6.1 / libxml2 2.9.14.

| Команда из PharmacyReserve | Наблюдение |
|---|---|
| `python3 tests/validate_docs.py` | PASS: план и хеши двух замороженных входов, ссылки, RTM, структура и примеры OpenAPI, поля событий, привязка запросов Postman, ссылочная структура BPMN и DI |
| `xmlstarlet val -w` на AS-IS/TO-BE .bpmn и .svg | Все четыре файла корректны как XML. XSD BPMN 2.0 и импорт в редактор отдельно не проверялись |
| SVG → PNG через локальные librsvg/Cairo | Оба SVG отрисованы, 1350×610 и 1760×735. Временные PNG использованы для проверки иллюстраций |
| `dotnet build reference-api -p:OfflineBuild=true -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline` | Успешная сборка, 0 warnings, 0 errors. OfflineBuild исключает runtime-пакет Npgsql |
| `dotnet run --project tests/protocol -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline` | 24 PASS. Проверены нормализация, числовые и размерные границы, точный TTL/переход UTC, форма ответа, обработка тела |
| `python3 -m py_compile tests/*.py` | Успешная проверка синтаксиса |
| `dotnet restore reference-api -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline` | BLOCKED, NU1101: Npgsql отсутствует в локальных источниках |
| HTTP/PG PR01–12, SQL, живой Postman/Newman | BLOCKED: PostgreSQL, psql, Npgsql и Newman недоступны в рабочей среде. Интеграционные проверки не запускались |

.NET запускался с `DOTNET_CLI_HOME=/tmp/pharmacy-cli` и пустым каталогом локального источника `/tmp/pharmacy-offline`. Загрузка пакетов и запуск внешних сервисов не выполнялись. Для локальных чистых проверок использованы консольный .NET harness и стандартная библиотека Python вместо зависимости от xUnit.

| Этап плана | Статус |
|---|---|
| P0.1–P0.2 | Артефакты и структурные проверки готовы. Полный BPMN/OpenAPI lint внешними валидаторами открыт |
| P0.3 | Два раунда независимой интерпретации завершены. Ни один из контекстов второго раунда не сообщил о critical/high; средние уточнения зафиксированы в журнале |
| P0.4 | Исходник reference API, миграция, suite и коллекция готовы к запуску. Живой gate BLOCKED |
| P0.5 | Индекс, walkthrough, change request и запись локальной валидации готовы. Живое доказательство зависит от P0.4 |
| P1 | Спецификация раздельных сервисов и протокола. Реализация и живые проверки за пределами этого P0 прогона |
