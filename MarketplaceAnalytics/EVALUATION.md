# Проверяемое покрытие функций
Не самооценка: карта требований и точек проверки.
| Требование | Реализация | Доказательство |
|---|---|---|
| Архитектура, БД, интеграции | docs/architecture.md, docs/schema.sql | ERD, SQL, сценарии ревизий |
| FIFO и остатки | server/Domain.cs | FifoTests.cs: 500 сценариев и эталоны |
| Прибыль, расходы, разрезы | server/report.sql, SqliteStore.cs | smoke.sh: SQL и HTTP |
| Период, детали, ввод | client/src/main.tsx, Program.cs | docs/browser-smoke.cjs |
| Ретроизменения, валидация | SqliteStore.cs, Domain.cs | smoke.sh: ошибки и атомарность |
| Эксплуатация и AI | docs/operations.md | ограничения и реальный процесс |
| Поддерживаемость | AGENTS.md, scripts/quality.py, .githooks | scripts/test-quality.sh |
| Запуск | README.md, Dockerfile | verify.sh, docs/validation.md |
Метрики и ограничения — README.md; результаты — docs/validation.md.
