# Повторная локальная валидация P0 · 2026-12-05 UTC

## Исходная копия и проверенные материалы

`git rev-parse HEAD` → 128, `fatal: not a git repository`. Файл `../SOURCE_REVISION` сообщает `98c31eb0e096070e99fb4f0ef553edc9c55b965a`; Git SHA независимо не установлен. SHA-256 неизменённого плана — `e714e0ed1b4cdf116937c4481a963a5dc42ebdb42875bb31e8f366388f803a69`. [Манифест финальных исходников, спецификаций и отчётов review и SQL smoke](continuation-SHA256SUMS) проверяется командой `sha256sum -c evidence/continuation-SHA256SUMS` из PharmacyReserve (113 файлов, PASS). SHA-256 манифеста — `d9b6f8a6c74c0c31a2ebb10269a3e4de930f3b71220ea1279da04de6f31792f3`. [Предыдущая запись](local-validation.md) сохранена.

Проверки независимой интерпретации запускались в отдельных AI-контекстах. [Команды, входы и выводы v3](independent/v3/requests.md) · [проверка реализации](independent/code-review.md) · [сопоставление и уточнения](independent/README.md).

## Команды и исходы

Среда: .NET SDK 10.0.112, Python 3.12.14, XMLStarlet 1.6.1 с libxml2 2.9.14, Node v24.20.0. Команды запущены из PharmacyReserve. Для .NET заданы `DOTNET_CLI_HOME=/tmp/pharmacy-cli`, `DOTNET_NOLOGO=1`, `DOTNET_CLI_TELEMETRY_OPTOUT=1`; локальный feed `/tmp/pharmacy-offline` пуст.

| Команда | Исход |
|---|---|
| `dotnet build reference-api -p:OfflineBuild=true -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline` | PASS, 0 warnings, 0 errors. Только компиляция API без runtime Npgsql. Запуск API с базой данных невозможен в этом режиме |
| `dotnet run --project tests/protocol -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline` | PASS, 31 проверки исполняемого C# Protocol. Воспроизведены исходные падения из-за lone surrogate и допуска произвольного media-параметра; регрессии проходят |
| `python3 tests/validate_docs.py` | PASS, структура и примеры OpenAPI, event v1 shape, сопоставление запросов Postman, локальные ссылки, RTM, BPMN/DI, хеши плана и замороженных входов |
| `(cd evidence/independent/v3/input && sha256sum -c ../SHA256SUMS)` | PASS, все 21 файла |
| `xmlstarlet val -w models/bpmn/*.bpmn models/bpmn/*.svg` | PASS, четыре XML-файла. Полная проверка BPMN XSD, импорт в редактор и рендер UML остаются открытыми |
| `python3 -m py_compile tests/*.py` | PASS, синтаксис Python |
| `node --check /tmp/pharmacy-postman.js` | PASS. Временный JS содержит объединённые `event.script.exec` коллекции и каждого запроса, в отдельных блоках. Проверен синтаксис скриптов |
| `dotnet build reference-api -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline` | BLOCKED, exit 1, NU1101, Npgsql 10.0.0 отсутствует в `/tmp/pharmacy-offline` и `/usr/lib/dotnet/library-packs` |
| `docker compose up -d db` | BLOCKED, exit 127, `docker: command not found`. В комплекте тестов предполагается готовая disposable PostgreSQL |
| `psql -X -v ON_ERROR_STOP=1 -f sql/001_p0.sql -f sql/002_fixture.sql -f sql/invariants.sql` | BLOCKED, exit 127, `psql: command not found`. Локальная попытка в sandbox. Отдельный запуск координатора указан ниже |
| `python3 tests/http_postgres.py` | BLOCKED, exit 1, `Missing prerequisites: PHARMACY_DISPOSABLE, PHARMACY_DB, PHARMACY_PSQL_DSN, psql executable`. API и PR01–PR12/CR-01 не стартовали |
| `newman run postman/p0.collection.json -e postman/local.environment.json` | BLOCKED, exit 127, `newman: command not found` |
| Python `socket.socket(AF_INET)`; `socket.socket(AF_UNIX).bind('/tmp/pharmacy-p0-probe.sock')` | BLOCKED, EPERM на создании IPv4 socket и на bind Unix socket соответственно |

Воспроизведение socket probe:

```sh
python3 - <<'PY'
import errno, socket
for family, address in [(socket.AF_INET, ('127.0.0.1', 0)), (socket.AF_UNIX, '/tmp/pharmacy-p0-probe.sock')]:
    stage = 'socket'
    try:
        with socket.socket(family) as sock:
            stage = 'bind'
            sock.bind(address)
            stage = 'listen'
            sock.listen()
    except OSError as e:
        print(f'{family.name} {stage}: {errno.errorcode[e.errno]} {e.strerror}')
    else:
        print(f'{family.name}: PASS')
PY
```

## SQL smoke координатора

Координатор выполнил `sql/001_p0.sql`, `sql/002_fixture.sql` и все пять запросов из `sql/invariants.sql` в свежем одноразовом контейнере PostgreSQL 16.15 с `--network none`. Результат PASS, каждый из пяти запросов вернул `0 rows`. [Команды и результаты запуска](postgres-smoke-2026-12-05.md).

## Границы результата

Открытые gates перечислены в [индексе](README.md). PR02/05/07/08/11/12 и CR-01 усилены явными SQL/HTTP утверждениями, включая ожидания блокировок, рестарты, replay, видимость по роли и сверку истории. SQL smoke подтверждает только начальную схему, загрузку fixture и инварианты на исходных данных. API, Npgsql, транзакции приложения, HTTP, конкурентные запросы, повторные попытки, рестарт и Newman остаются непроверенными. P0.4 остаётся открытым. Длительный отказ всего набора выбранных задач может задержать следующие партии; восстановление предполагает конечное освобождение блокировок. P0 UNKNOWN управляется локальным fake, а все записи состояния и остатка используют один PostgreSQL commit. P1 runtime и измерения SLO открыты.
