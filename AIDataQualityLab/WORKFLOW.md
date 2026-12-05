# Запуск в RDC

Python 3.12. Подготовьте две одноразовые базы отдельно, если запускаете также расширенный снимок. В первой базе нужны `data/schema.sql` и `data/seed.sql`, во второй дополнительно `data/expanded.sql`. Обе называются `ai_dq_lab` и находятся на отдельных экземплярах PostgreSQL. Для P0 (AD01–AD12) нужна только первая. Доступ по фиксированной роли `ai_dq_reader`. Локальный Compose привязывает порт к loopback и использует trust для синтетической изолированной базы.

```bash
cd AIDataQualityLab
python3.12 -m venv .venv
source .venv/bin/activate
python -m pip install -r requirements.txt
sha256sum -c evaluation/FROZEN.sha256
# На машине с disposable Docker, под управлением координатора:
docker compose up -d --wait db
source .env.example
# При необходимости переопределите AI_DQ_OLLAMA_URL доверенным приватным адресом RDC.
# Проверьте на сервере, что qwen3:8b уже установлен и Ollama видит GPU.
python -m experiments.run --mode live --split core --cases AD01 AD07 --reps 1 --out runs/smoke
python -m experiments.run --mode live --split core --reps 3 --workers 1 --out runs/p0
python -m evaluation.run --mode replay --input runs/p0 --out runs/p0-report
```

Повторите ту же команду с тем же каталогом для продолжения. `--retry-infra` также повторяет завершившиеся инфраструктурным сбоем попытки и хранит старые записи. При изменении параметров, версии кода или эталона используйте новый каталог. Порядок [кейс, повтор, A/B/C] фиксирован, при `--workers > 1` время завершения может различаться. Все повторы используют seed 1729 и temperature 0. Ollama определяет расположение вычислений на сервере. Факт использования GPU подтверждайте отдельно выводом `ollama ps` во время работы. Conninfo и URL не записываются в manifest. Не размещайте реальный conninfo в репозитории.

Для P1 задайте `AI_DQ_CONNINFO_EXPANDED` и используйте `--split all --reps 3`. Для сопоставления retrieval с полным каталогом повторите эксперимент с `--catalog retrieved` и отдельным `--out`. В каталогах каждого запуска остаются JSON попыток и manifest. В отчёте видны пропуски, включая прерванный запуск. Для вывода только P0 запускайте `--split core`.

## Детерминированные проверки

```bash
python -m unittest discover -s tests -v
python -m pytest -q
AI_DQ_PG_TEST=1 python -m pytest -q
```

Интеграционные проверки используют только подготовленную disposable БД. Для полной проверки также задайте `AI_DQ_CONNINFO_EXPANDED`. Скопируйте журнал `manifest.json` и JSON попыток после завершения запуска. При передаче артефактов приложите версии PostgreSQL/Ollama и подтверждение модели и GPU с сервера. Оставьте реальные credentials и endpoint вне публикуемого набора.
