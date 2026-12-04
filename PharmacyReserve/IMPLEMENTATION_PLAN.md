# Pharmacy Reserve — план реализации

Статус: проектирование; документация, код и проверки ещё не реализованы. P0 — аналитическая спецификация, независимая проверка её однозначности и исполняемая проверка критических контрактов. P1 — уточнение процесса и расширение референсного API. P2 — дополнительные интеграции/UI при наличии обоснования. Следовать корневому AGENTS.md. Условная аптечная сеть, вымышленные товары и остатки, никакой информации о работодателях, кандидатах, реальных пациентах, рецептах или персональных данных.

## 1. Цель и границы

Показать компетенции системного аналитика: выявление потребностей, бизнес-процессы, требования, альтернативы, интеграции, моделирование данных, REST/HTTP/JSON, синхронные и асинхронные взаимодействия, OpenAPI, Postman, SQL, критерии приёмки и управление изменениями. Первичный результат — согласованная спецификация, достаточная для независимой реализации и тестирования. Не делать полноценный интернет-магазин, мобильное приложение, ERP, оплату, рецептурные/медицинские процессы или реальную аптечную интеграцию. Никакой медицинской рекомендации. Демонстрация на синтетических данных, не production.

Stakeholders (гипотезы, не результаты интервью): покупатель, сотрудник аптеки, оператор каталога/остатков, продуктовый владелец, интеграционная команда, QA, эксплуатация. Цели: избежать подтверждения отсутствующего товара, показывать понятный статус, уменьшать ручное выяснение, сохранять трассируемость. KPI как гипотезы: доля подтверждённых резервов, доля истёкших, доля отказов из-за устаревших остатков, время подтверждения, расхождения сверки. Без измерений не обещать бизнес-эффект. AS-IS — условная модель процесса, подлежит валидации; не выдавать за обследование реальной сети.

## 2. Аналитический процесс

- Vision & Scope: проблема, цели, акторы, in/out, ограничения, словарь, assumptions/open questions, варианты решения. Зафиксировать приоритеты Must/Should/Could и источник каждого требования (синтетическое интервью/явное допущение). Список вопросов владельцу продукта и принятых для демо решений с последствиями. Не оставлять блокирующие неоднозначности в P0.
- BPMN 2.0 AS-IS/TO-BE: корректные пулы, дорожки, message flows между участниками, sequence flows внутри, gateway, события timeout/отмены/недоступности; легенда. Исходники .bpmn и SVG/PNG; открыть валидатором/редактором. AS-IS и TO-BE сравнить по рискам.
- Use cases: id, актор, предусловие, trigger, основной поток, альтернативы, исключения, постусловия, правила, критерии приёмки Given/When/Then. Не сводить системный анализ к happy path.
- UML sequence для подтверждения, гонки, timeout/retry, выдачи/отмены; UML state machine для резерва; C4 context/container для границ, направления связей и ответственности. Обозначить target vs reference API. Не называть обычную схему BPMN/UML без соответствия нотации.
- NFR и эксплуатация: логирование correlation ID, отсутствие личных данных в логах, наблюдаемость pending/reconciliation, ограничение ресурсов, обработка недоступности и контролируемый rollout. Все SLO — цели демо, не production измерения.
- RTM: requirement_id → use case → business rule → API/event → entity/invariant → acceptance test → evidence/status. Проверка отсутствия orphan требований/тестов, уникальных ID и валидных ссылок. Scope/change log: пример изменения TTL (например 30→45 минут) с анализом влияния на BPMN, state machine, API, данные, тесты и релиз; не менять исторические доказательства задним числом.

## 3. Решения, подлежащие закреплению в спецификации

Для P0 выбрать одну явную модель: inventory/holds — единственный авторитетный источник выделения и списания количества, сервис резервов владеет публичным жизненным циклом и не подтверждает резерв до успешного выделения всех строк. Reference API может реализовать обе логические ответственности в одном PostgreSQL transaction boundary (модульный монолит), внешняя аптечная система представлена контролируемым fake adapter; не утверждать распределённую атомарность. Асинхронный вариант с реальным разделением БД — P1, ADR описывает saga, compensations, idempotency, outbox и reconciliation. Запрещено подтверждать PENDING как CONFIRMED при недоступности источника.

Бизнес-правила (выбранные для демо):
- Резерв на одну аптеку, целочисленное положительное количество; all-or-nothing по всем позициям, неполный резерв возвращает альтернативу/отказ, только после отдельного согласия — новый запрос. Не резервировать на основании только cached availability.
- Остаток available = on_hand − held; величины неотрицательны; held соответствует активным выделениям. При подтверждении атомарное выделение, при отмене/истечении ровно одно освобождение, при выдаче — ровно одно списание on_hand и held. Нельзя резервировать сверх остатка, даже при параллельных запросах.
- TTL от момента подтверждения (30 минут для демо, параметр), UTC server clock; при now >= expires_at выдача запрещена, expire/выдача/отмена сериализуются, политика tie-break через транзакционный lock и проверку времени внутри него. Определить последствия задержанной обработки expiry: статус/выдача проверяют effective expiry, освобождение происходит один раз при обработке; не обещать мгновенную доступность до commit.
- Цена: фиксировать snapshot на подтверждении (без оплаты); изменение каталога не меняет цену подтверждённого резерва, после истечения нужен новый резерв. Если бизнес-политика изменится — change request. Количество подтверждённого резерва не редактировать в P0: отменить и создать новый; пользователь явно предупреждён, новый резерв не гарантирован.
- Статусы REQUESTED/PENDING (если внешний результат неизвестен), CONFIRMED, REJECTED, CANCELLED, EXPIRED, COLLECTED. State table для каждого перехода: from/event/to/guard/actor/side effect/idempotency/error. Терминальные состояния неизменяемы. Повтор выдачи того же события no-op, позднее/чужое событие не меняет резерв. Unknown external outcome → PENDING + retry/reconcile, не слепое повторное списание.
- Идемпотентность create: key scoped by demo principal, request fingerprint, повтор одинакового запроса возвращает тот же id и исходный результат, иной payload → 409; срок хранения и replay policy явно указать. Повтор отмены допустим как no-op для CANCELLED, иные terminal conflicts — 409. Доступ к чужому резерву запрещён; demo principals фиксированы, production authentication не заявлять.
- Временные и идентификационные предпосылки проверять в API, а не только на UI. Журнал событий с reservation_id, correlation_id, event_id, timestamp и outcome, без реальных ПДн.

## 4. Контракты и модели

ERD: Pharmacy, Product, Stock(pharmacy_id, product_id, on_hand, held, version), Reservation(id, principal, pharmacy_id, status, timestamps, version), ReservationLine(product_id, qty, price_snapshot), Hold/Allocation (либо явный эквивалент с lifecycle), IdempotencyRecord, ProcessedEvent; PK/FK, unique keys, cardinality, money decimal, indexes для expiry и status. Схема SQL в disposable PostgreSQL, миграции/seed. SQL examples: текущая доступность, активные/истёкшие резервы, несогласованные held/allocations, доля rejected по причинам, JOIN/aggregation с предотвращением fan-out.

API OpenAPI 3.1 (или 3.0 с аргументацией), схемы request/response, required/nullable, enums, example, currency/quantity/time semantics, validation, headers, correlation/idempotency, consistent RFC 9457-style errors. 
- GET /pharmacies/{id}/availability?productId=... — информационный snapshot с timestamp; не гарантия резерва.
- POST /reservations — create; 201 confirmed, 202 pending (если поддерживается), 400 malformed/validation, 401/403 или 404 для недоступного ресурса по единой политике, 409 insufficient stock/idempotency mismatch, 503 только когда известно, что операция не принята (иначе pending). Уточнить статус rejected и способ получения результата; не смешивать два исхода.
- GET /reservations/{id} — state/lines/timestamps/price snapshot, documented access.
- POST /reservations/{id}/cancel — идемпотентная отмена, конфликт при COLLECTED/EXPIRED.
- POST /reservations/{id}/collect — только pharmacy actor, проверка expiry/status, повтор event ID не списывает второй раз.
- Internal expiry/reconciliation worker; internal events contract (version, event id, aggregate id/version, occurred_at, correlation id, payload); не выставлять internal admin endpoints наружу.
Postman collection + local environment (без секретов): positive/negative responses, schema validation, idempotency, conflict, forbidden, seed/reset; запуск Newman или совместимого runner на disposable API. Примеры запросов/ответов совпадают с OpenAPI. Реальный Postman/Newman run отдельно от mock contract validation.

## 5. Матрица сценариев и инвариантов

| ID | Сценарий | Измеримый ожидаемый результат |
|---|---|---|
| PR01 | Резерв двух доступных товаров | CONFIRMED, held увеличен на qty для обеих строк, цена snapshot |
| PR02 | Два конкурента за последнюю упаковку | Ровно один подтверждён; второй 409/rejected; available >= 0 |
| PR03 | Устаревший cached stock | Проверка авторитетного остатка перед confirm, нет ложного подтверждения |
| PR04 | Изменение количества | P0: отмена+новый запрос, явное предупреждение; старый hold освобождён ровно раз |
| PR05 | Истечение TTL | Fake clock at boundary; выдача после expiry запрещена, hold освобождается один раз |
| PR06 | Отмена/повтор отмены | CANCELLED, повтор no-op, stock не увеличен сверх исходного |
| PR07 | Недоступность аптечной системы | Unknown outcome pending; retry/reconcile, нет подтверждения без доказательства |
| PR08 | Повтор/позднее событие выдачи | COLLECTED один раз; duplicate/stale event не меняет остаток |
| PR09 | Одной позиции нет | All-or-nothing: ни одна позиция не остаётся held; альтернативное предложение не резерв |
| PR10 | Изменение цены | Confirmed snapshot неизменен, новый резерв получает актуальную цену |
| PR11 | Гонка отмены/выдачи/expiry | Один допустимый terminal outcome, нет двойного release/decrement |
| PR12 | Сбой между шагами и восстановление | P0 transaction rollback/restart либо controlled pending; P1 durable reconciliation по идентификаторам; доказать отсутствие stranded holds |

Дополнительно: invalid qty, unknown product/pharmacy, wrong principal, reused key different payload, duplicate payload concurrent, retry after timeout, mixed terminal state, UTC/date boundary. Инварианты: I01 stock nonnegative/held<=on_hand; I02 active allocations sum == held; I03 terminal release/collect exactly once as DB effect (не внешняя exactly-once); I04 legal transition + version; I05 no confirmation without allocation; I06 idempotency fingerprint; I07 access isolation; I08 traceability. SQL checks и concurrent integration tests проверяют после каждого сценария и после restart. Не имитировать concurrency последовательными запросами.

## 6. Независимая проверка аналитики

1. Аналитик фиксирует спецификацию, версии, assumptions, open questions, RTM; утверждает решения для P0.
2. Отдельный Codex CLI в чистом контексте получает только эту спецификацию и роль разработчика; делает implementation design/минимальный API без подсказок автора. Другой независимый контекст — QA, проектирует acceptance tests и expected outcomes до просмотра кода. Записать версии, входные файлы и выводы; не выдавать AI-review за человеческий.
3. Сопоставить их трактовки: state/side effects/errors/TTL/price/partial/permissions, список вопросов и противоречий. Каждое расхождение → ambiguity ID, исходная фраза, альтернативы, решение, правка, regression case. Не исправлять тесты под ошибочный код.
4. Повтор на новых контекстах; для P0 нет нерешённых critical/high (влияющих на остатки, статусы, access или API compatibility), все обязательные требования имеют проверку. Остальные вопросы явно отмечены.
5. Reference API: ASP.NET Core/.NET 10 + PostgreSQL + xUnit (Testcontainers/Compose); минимальные handlers и fake external adapter. Можно использовать паттерны ../dotnet-outbox/README.md, не копировать весь продукт. OpenAPI contract-first, фактические HTTP responses validate against contract; SQL проверяет инварианты. Если fake — пометить, не утверждать реальную интеграцию.

## 7. Этапы, критерии приёмки и доказательства

| Этап | Артефакты | Gate |
|---|---|---|
| P0.1 | Vision/scope, glossary, stakeholder questions, AS-IS/TO-BE, requirements register | BPMN синтаксически валиден, границы и assumptions явно указаны, Must требования уникальны/проверяемы, нет неподтверждённых реальных интервью |
| P0.2 | Use cases PR01–12, UML sequence/state, C4, ERD, rules, OpenAPI/events, SQL, RTM, Postman | Все 12 сценариев имеют однозначные guards/outcomes и Given/When/Then; модели/контракты согласованы; lint/validation PASS, все Must покрыты RTM, нет orphan IDs |
| P0.3 | Независимые developer/QA review, ambiguity log, revised spec | Входы/выходы сохранены, критичные неоднозначности исправлены, повторная проверка проходит, traceability обновлена; нерешённые P0 блокеры явно видны |
| P0.4 | Минимальный reference API, disposable PG, Postman/SQL/integration tests | Реальные HTTP/PG PR01–12 в рамках заявленной P0 модели, concurrency PR02/11, retry, restart/rollback, access negative PASS; Postman/Newman отчёт, DB invariants PASS; при отсутствии P1 интеграции PR07/12 ограничены documented fake/transaction boundary |
| P0.5 | README, короткий walkthrough, change request, evidence | За 3 минуты можно открыть BPMN→use case→OpenAPI→test/result; чистый reviewer воспроизводит проверки; изменение TTL имеет impact analysis и новые acceptance tests, старые результаты не переименованы |
| P1 | Реальная асинхронная интеграция локальных сервисов, outbox/reconciliation, event order | Две независимые disposable DB/сервиса, crash/retry/replay/unknown outcome tests, convergence и отсутствие stranded holds в определённых failure modes; отдельные доказательства, не заявлять distributed exactly-once |
| P2 | UI/админка/аналитика KPI | Только при пользе; не блокирует документацию/готовность |

## 8. Планируемая структура и воспроизводимость

README.md; requirements/{vision,glossary,requirements,use-cases,change-log,traceability}; architecture/{c4,adr}; models/{bpmn,uml,erd} (редактируемые исходники + рендеры); contracts/{openapi.yaml,events}; postman/; sql/; reference-api/; tests/; evidence/. Один краткий индекс, ссылки относительные; никакого дублирования содержания. Русский язык бизнес-документации, короткие англоязычные имена идентификаторов. Планируемые команды: validate-docs, OpenAPI lint, docker compose up -d db, dotnet test, Newman run, SQL invariant check; фактические команды и версии закрепить в README. CI: doc/contract checks и disposable integration, без доступа к production.

## 9. Definition of Done

P0.1–P0.5 PASS с фактическим evidence или явный BLOCKED; не выдавать план и mock за работающий проект. Независимый строгий reviewer оценивает спецификацию на реализуемость, тестопригодность, непротиворечивость, trade-offs; критичные замечания блокируют готовность. Код вторичен, но служит проверкой документации. Сохранить SHA, команды, отчёты, версии, негативные тесты и ограничения. Демонстрация: PR02 и PR11 (почему stock не уходит в минус и не освобождается дважды), PR07 (неизвестный внешний исход), одно изменение требований. Автор должен объяснить решения и диаграммы без агента. Индекс портфолио обновлять только после готовности; ничего не отправлять работодателям автоматически. 
