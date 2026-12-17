# Marketplace Analytics — управленческая аналитика
Локальный .NET 10 / React / TypeScript / SQLite; синтетические данные, без реальных API.

## Запуск
Docker: docker compose up --build; http://127.0.0.1:5187.
Без Docker: .NET SDK 10, Node.js 22+ (для пересборки UI).
```sh
cd client
npm ci && npm run check && npm run build
cd ../server
dotnet restore --locked-mode
dotnet run --urls http://127.0.0.1:5187
```
UI включён. БД: MARKET_DB. Сброс: MARKET_ENABLE_RESET=1. POST: X-MARKET-Intent: write, Host/Origin. Только localhost, без production auth.

## Проверка
bash verify.sh (Linux, curl, Python 3); из server: dotnet run -- --self-test и dotnet run -c Release -- --benchmark.
Эталон (₽): выручка 6900, FIFO 4000, комиссия 690, логистика 270, реклама 330, расходы 1290, прибыль 1610, маржа 23,33%, остатки 2800.
FIFO: A 800+1000, A 1000, Б 2×600.
Git hooks: в отдельной копии вне монорепозитория — sh scripts/install-hooks.sh; git add -A; python3 scripts/quality.py. Правила — AGENTS.md.

## Документы
EVALUATION.md — карта функций; docs/architecture.md и schema.sql — целевая архитектура; operations.md — эксплуатация; validation.md и dashboard.png — проверки.

## AI-native: качество и экономика контекста

Принципы: [Microsoft CATES 1.0](https://github.com/microsoft/cates/blob/main/CATES-v1.0.md), [OWASP Secure Coding with AI](https://cheatsheetseries.owasp.org/cheatsheets/Secure_Coding_with_AI_Cheat_Sheet.html), [OpenAI Codex review rules](https://developers.openai.com/blog/custom-code-review-rules-for-codex). Практики, не сертификация.

Контекст: авторские символы / 4…/2,5 (эвристика); артефакты отдельно.

Полного SAST и аудита безопасности нет.

≈21 тыс. токенов (16–26 тыс.), AGENTS.md ≈0,8 тыс. VPT: единицы пользы / тыс. токенов выбранных файлов (символы/3,25). Области пересекаются; единицы неравноценны, не суммировать.

| Польза | Единицы / тыс. токенов (≈) | Корпус |
|---|---:|---|
| Функциональная | 8/8.4 = 1.0 | Program.cs, Domain.cs, SqliteStore.cs, report.sql, main.tsx, OperationEditor.tsx, style.css; 8 функций |
| Архитектурная | 5/2.0 = 2.5 | architecture.md, schema.sql; 5 решений |
| Знания | 5/0.9 = 5.6 | operations.md; 5 тем |
| Проверочная | 16/3.7 = 4.3 | FifoTests.cs, smoke.sh, browser-smoke.cjs; 6 бизнес + 10 HTTP групп |
| Поддерживаемость | 4/2.3 = 1.7 | AGENTS.md, quality.py, test-quality.sh, pre-commit; 4 барьера: partial, файл, сумма, число |
| Безопасность | 4/3.4 = 1.2 | Program.cs, SqliteStore.cs, quality.py; 4 защиты: POST/Origin, Host, SQL, секреты |
| Эксплуатация | 3/0.3 = 8.7 | Dockerfile, compose.yaml, verify.sh; 3 процедуры: сборка, запуск, проверка |
Весь корпус: 8/21 ≈ 0,38. Не рейтинг.
