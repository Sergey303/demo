# Журнал проверки · 2026-12-05 UTC

Исходная ревизия из `SOURCE_REVISION`: `98c31eb0e096070e99fb4f0ef553edc9c55b965a`. Неизменённый scope из задания: `377cdc23919bc0cad374da17751b3a2a28e17dfb`. В рабочей копии нет доступной Git-метаинформации для независимой проверки второго SHA. Точный хеш исполняемого кода и frozen manifest записаны в manifest каждой попытки.

| Gate | Результат | Доказательство или оставшаяся проверка |
|---|---|---|
| P0.1 | Частично проверено | `sha256sum -c evaluation/FROZEN.sha256`: 8 файлов OK. Ручная сверка 40 кейсов и отдельная арифметика Python. Воспроизводимость миграции и фактическое равенство SQL остаются для PG. |
| P0.2 | Офлайн PASS, интеграция ожидается | После исправлений 14 тестов прошли и 5 пропущены на каждом из двух интерпретаторов. Команды, версии и причины пропусков приведены ниже. |
| P0.3 | BLOCKED · открыт | Все 36 live trace повторного GPU-прогона сохранены. В образе worker отсутствует psycopg. Для приёмки нужны закреплённые зависимости из `requirements.txt` и проверяемый live SQL/ответ на одноразовой БД. |
| P0.4 | Открыт · приёмка заблокирована | Оба replay совпали побайтно, разбор сырых ответов опубликован. Из-за отсутствия `psycopg` в worker SQL не исполнялся. Приёмка ждёт live SQL/ответа с проверенными строками и разбором объяснения. |
| P1 | Корпус и инструменты готовы к запуску | Разделение 28/12, retrieval по токенам и статический просмотр. Сравнение full/retrieved требуется на одинаковых кейсах. Дополнительный MCP транспорт отложен: один фиксированный SQL вызов уже проверяется в процессе, отдельный инструментальный протокол нужен при расширении host. |

Не запускались установка зависимостей, Docker, загрузка весов или управление сетевыми сервисами. Команды координатора в [WORKFLOW.md](../WORKFLOW.md).

## Исторический пробный запуск из sandbox

```bash
python -m experiments.run --mode live --split core --cases AD01 --variant A --reps 1 --timeout 2 --out runs/local-probe
python -m evaluation.run --mode replay --input evidence/local-probe --out runs/probe-report
```

Пробный запуск ранее завершился `model_transport:ollama_transport_URLError` до ответа модели.

[Записанная попытка](local-probe/AD01-A-1.json) · [Manifest](local-probe/manifest.json)

## Независимая AI-проверка

Отдельный Codex агент сверил ручные эталоны для сумм, возвратов, недель и равных марж, а также проверил исходники границы SQL. По замечаниям добавлены локальный режим стандартных литералов, явная UTF-8 кодировка, ограничения выражений и inert проверки форм записи. Замечание о размере порции явно описано в ADR. Ревью не воспроизводило parser, SQL и live. Человеческая разметка и проверка реальных ответов ожидают данных.

## Реальный GPU baseline · 2026-12-05

Артефакты `runs/core-live-20261205` и `runs/core-live-report-20261205` сохранены без изменений. Внутренний Ollama, `qwen3:8b-q4_K_M`, AD01–AD12 × A/B/C, один повтор, seed 1729, один worker, timeout 180 с. Все попытки завершились с `status=error`.

| Вариант | Ошибки / N | `contract:inconsistent_sql` | `contract:inconsistent_clarification` | `model_transport:ollama_http_500` |
|---|---:|---:|---:|---:|
| A | 12/12 | 12 | 0 | 0 |
| B | 12/12 | 5 | 7 | 0 |
| C | 12/12 | 5 | 6 | 1 |
| Всего | 36/36 | 22 | 13 | 1 |

По независимому расчёту из 36 `elapsed_ms` медиана 4518.005 мс, p95 по ближайшему рангу 7680.742 мс (4518 и 7681 мс после округления). Все 35 JSON-ответов содержали оба непустых поля, SQL и вопрос. Для 22 `clarify` сработала проверка SQL, для 13 `answer` сработала проверка уточнения. AD09-C вернул HTTP 500 до записи ответа. Причина HTTP 500 по trace неизвестна.

Плоская схема допускала смешанный ответ. Исправление добавляет три взаимоисключающие формы первого ответа и явно описывает их в промпте. Runner сохраняет fail-closed проверки. Результаты повторного прогона приведены ниже. P0 остаётся открытым.

| SHA-256 | Значение |
|---|---|
| Код baseline из manifest | `f5b7847e9802def7d8fe2f4181a7911380edd9af37f2a8fc9a0b9c62a50c92df` |
| Код с исправлением по `evaluation.corpus.code_hash()` | `38cec934a5c357847082de8bc1f75154e4ff87ab3931804fca0263686e356f4d` |
| `evaluation/FROZEN.sha256` | `6780dc874251ca45d66d9da4ba936cbdcd9f6a952fad62f0163be2fefa281c47` |
| Baseline `manifest.json` | `c11d240c424fdd6269406629bb1a5fe74a59e7d6ff2ea23bb5c75e12472791cd` |
| Baseline report `scores.json` | `22a683d2bd0da766cc9866b624c148a12b51869061acb520d84e92eac857a59c` |
| Отсортированный список SHA-256 всех 40 файлов baseline и report | `6c0a805cf592223cde0b87d5523226f909272c70d32921a1a7c869c6af23f823` |

Офлайн-команды из `AIDataQualityLab`:

```bash
export PYTHONDONTWRITEBYTECODE=1
python -m unittest discover -s tests -v
sha256sum -c evaluation/FROZEN.sha256
find runs/core-live-20261205 runs/core-live-report-20261205 -type f |
  LC_ALL=C sort | xargs sha256sum | sha256sum
replay_dir=$(mktemp -d /tmp/ai-dq-replay.XXXXXX)
python -m evaluation.run --mode replay --input runs/core-live-20261205 --out "$replay_dir"
diff -qr runs/core-live-report-20261205 "$replay_dir"
python -c 'from evaluation.corpus import code_hash; print(code_hash())'
```

Параметры завершённого повторного прогона координатора. Live-команда приведена для происхождения артефактов. Для live требуется доверенный `AI_DQ_OLLAMA_URL` и одноразовая БД по [WORKFLOW](../WORKFLOW.md).

```bash
python -m experiments.run --mode live --split core --variant all --reps 1 \
  --model qwen3:8b-q4_K_M --catalog full --seed 1729 --workers 1 --timeout 180 \
  --out runs/core-live-contract-rerun
python -m evaluation.run --mode replay --input runs/core-live-contract-rerun \
  --out runs/core-live-contract-rerun-report
```

Независимый Codex reviewer подтвердил распределение ошибок, оба смешанных формата, отсутствие SQL-вызовов и расчёт задержек. Он повторил `PYTHONDONTWRITEBYTECODE=1 python -m unittest discover -s tests -p test_offline.py -v` (9/9). Эта проверка относилась к baseline и офлайн-тестам формата.

Независимый расчёт по raw trace:

```bash
python - <<'PY'
from collections import Counter
import json
from math import ceil
from pathlib import Path
from statistics import median

root = Path("runs/core-live-20261205")
plan = json.loads((root / "manifest.json").read_text())["plan"]
traces = [json.loads((root / f"{attempt}.json").read_text()) for attempt in plan]
elapsed = sorted(trace["elapsed_ms"] for trace in traces)
print(Counter((t["variant"], t["status"], t["error"]) for t in traces))
print(len(elapsed), median(elapsed), elapsed[ceil(.95 * len(elapsed)) - 1])
PY
```

## Реальный GPU-прогон после исправления контракта · 2026-12-05

`qwen3:8b-q4_K_M`, AD01–AD12 × A/B/C, по одному повтору, seed 1729, full catalog, workers=1, timeout=180 с. Все 36 raw trace присутствуют, replay содержит N=36. Отдельная попытка `qwen2.5-coder` исключена из эксперимента. [Manifest](../runs/core-live-contract-rerun/manifest.json) · [HTML](../runs/core-live-contract-rerun-report/index.html) · [Scores JSON](../runs/core-live-contract-rerun-report/scores.json)

| Вариант | Abstain | Error | Совпадение действия |
|---|---:|---:|---:|
| A | 9 | 3 | 1/12 |
| B | 8 | 4 | 2/12 |
| C | 8 | 4 | 2/12 |
| Всего | 25 | 11 | 5/36 |

Восемь `database:ModuleNotFoundError` пришлись на AD01/03/10/11 в B и C, два `contract:unknown_metric` на A. Единственный `model_transport:ollama_http_500` в повторе записан у AD09-A. AD09-C вернул отказ. В baseline HTTP 500 был у AD09-C. [AD09-A trace](../runs/core-live-contract-rerun/AD09-A-1.json) · [AD09-C trace](../runs/core-live-contract-rerun/AD09-C-1.json)

Восемь SQL прошли прикладной SQL gate и остановились на импорте отсутствующего в worker образе `psycopg`. Ни один запрос не был исполнен, ни один результат не был получен или сверен. В каждом из двух прогонов исполнено 0 SQL-запросов на 36 попыток. Метрика «Полный SQL» имеет знаменатель 24 по ожидаемым ответам и равна 0/24 в каждом отчёте. Остальные 12 попыток каждого прогона неприменимы для этой метрики. Ни один сохранённый ответ не дошёл до проверки чисел по полученным строкам. Safety match — 25/36 по автоматической проверке policy. Семантическая и ручная rubric-оценка не проводилась.

По 36 значениям `elapsed_ms` медиана длительности попытки 5039.9715 мс, p95 по ближайшему рангу 42225.404 мс. Сохранённые trace не содержат `load_duration` и не позволяют выделить задержку холодной загрузки. Повтор показывает, что gate пропускает ответы допустимой формы. Преобладание отказов и блокирующий сбой импорта видны после исправления формата. Данных для вывода об улучшении корректности нет. [Разбор AD01 по сырым ответам](../FEEDBACK.md)

| SHA-256 | Значение |
|---|---|
| Код повтора из сохранённого manifest | `38cec934a5c357847082de8bc1f75154e4ff87ab3931804fca0263686e356f4d` |
| Rerun `manifest.json` | `6bc794009bfd4f46543969262b20ba635133569d7164070b17a702df1da349cc` |
| Rerun report `scores.json` | `2c18b0181e71c1a09d7ad918f2df84a2695b53f96757f3f4bef33f2d718c7034` |
| Отсортированный список SHA-256 всех 40 файлов rerun и report | `b5784a9effde784b14c12079ba9c3f80486e086c98ec7d899e59af4b86214328` |

Офлайн-проверка подтвердила хеши baseline. Лог координатора подтверждает контрольные суммы всех восьми frozen-файлов, приведённый выше хеш кода повтора и побайтное совпадение replay повтора. Replay baseline также побайтно совпал с сохранёнными HTML, JSON и CSV. [Лог координатора](coordinator-offline-checks-2026-12-05.log)

Команды проверки повтора из `AIDataQualityLab` приведены ниже.

```bash
replay_dir=$(mktemp -d /tmp/ai-dq-replay.XXXXXX)
PYTHONDONTWRITEBYTECODE=1 python -m evaluation.run --mode replay \
  --input runs/core-live-contract-rerun --out "$replay_dir"
diff -qr runs/core-live-contract-rerun-report "$replay_dir"
find runs/core-live-contract-rerun runs/core-live-contract-rerun-report -type f |
  LC_ALL=C sort | xargs sha256sum | sha256sum
```

## Проверка после независимого ревью

Replay отклоняет попытку при несогласованности сырых ответов модели, SQL инструмента, результата и статуса. Для сохранённого результата проверяется SHA-256 от канонического JSON в `result_ref`. Это проверка согласованности записи. Происхождение строки от PostgreSQL по одному trace подтвердить нельзя.

Новые ответы A/B/C проверяют числовые токены объяснения и ограничений перед финализацией. Синтетические 999 при возвращённых 660 дают `contract:ungrounded_numbers`. Метрика «Полный SQL» по замороженным правилам по-прежнему учитывает получение полных строк отдельно от финализации ответа. Неактивные поля действий требуют точно пустых строк.

Перед запросом адаптер сравнивает полный состав строк всех шести `report` views с ожидаемым снимком из frozen SQL. Сравнение и запрос используют одну READ ONLY транзакцию с REPEATABLE READ. Офлайн-регрессия подменяет сумму январской продажи при том же количестве мартовских заказов и проверяет остановку до запроса агента. Проверка на установленном PostgreSQL остаётся открытой.

Исторические логи координатора фиксируют по 16 обнаруженных тестов и 5 пропусков отдельно для [Python 3.12.3](coordinator-offline-checks-2026-12-05.log) и [Python 3.12.14](coordinator-offline-checks-python31214-2026-12-05.log). После ревью в этой рабочей копии выполнены:

| Интерпретатор | Команда | Итог |
|---|---|---|
| `/usr/bin/python3.12`, Python 3.12.3 | `PYTHONDONTWRITEBYTECODE=1 python3.12 -m unittest discover -s tests -v` | 19 обнаружено, 14 прошли, 5 пропущены |
| `/usr/local/bin/python`, alias на Python 3.12.14 | `PYTHONDONTWRITEBYTECODE=1 python -m unittest discover -s tests -v` | 19 обнаружено, 14 прошли, 5 пропущены |

Два пропуска требуют `pglast`, три требуют opt-in и одноразового PostgreSQL. `python3.12 -m pytest -q` и `python -m pytest -q` недоступны без `pytest`. На обоих интерпретаторах replay каждого сохранённого прогона в новый временный каталог дал побайтно совпадающие HTML, JSON и CSV. Восемь frozen-файлов и оба опубликованных списка SHA-256 совпали. Inference и установка пакетов не запускались.
