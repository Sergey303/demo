# Training Simulator — план реализации

Актуальное состояние реализации и приёмки описано в [README](README.md) и [журнале проверок](evidence/STATUS.md). Ниже сохранены исходные требования плана.

P0 — локальный интерактивный C# / OpenGL тренажёр с детерминированным ядром и одним полным упражнением. P1 — дополнительные упражнения, улучшение визуализации и локальное сетевое взаимодействие. P2 — Unity-клиент и/или небольшой C++ модуль только если дают новое доказательство компетенции. Следовать корневому AGENTS.md. Публичный учебный проект, без упоминания конкретных работодателей и без закрытых материалов.

## 1. Цель и границы

Продемонстрировать навыки C#, ООП, алгоритмов и структур данных, линейной алгебры/геометрии, 3D-графики, сетевого взаимодействия (P1), диагностики и тестирования. Рецензент должен за 2–3 минуты увидеть упражнение, ошибки и оценку, затем открыть математическое ядро и воспроизвести тесты. Не ограничиваться вращающимся кубом; не строить промышленный симулятор, сложный физический движок, VR/AR, сертифицированную систему безопасности, реальные инструкции управления оборудованием. Все размеры, скорости, ограничения и баллы — условные параметры учебной игры; проект не предназначен для подготовки операторов реального оборудования.

Учебный сценарий: переместить виртуальный груз из стартовой области в целевую через условный склад, избегая препятствий и запрещённых зон; выполнить задание с корректным сбросом и повторным прохождением. Форма объектов — примитивы (куб, параллелепипед, трос, упрощённая рама), без сторонних моделей. Успех — груз целиком внутри цели, допустимая высота, скорость ниже порога в течение заданного времени, нет fatal violation. Все параметры в версионированном JSON сценарии.

## 2. Архитектура и технологические решения

- .NET 10/C#, OpenTK/OpenGL (совместимый core profile, закрепить версию зависимости после проверки Windows/Linux), System.Numerics, xUnit. Ядро без OpenGL/оконной системы; рендерер читает immutable snapshot, input mapper выдаёт команды, не меняет физику непосредственно. Достаточно примитивного освещения и HUD; не использовать тяжёлый движок в P0, чтобы показать математику. Если Linux headless не поддерживает нужный GL, фиксировать как BLOCKED для GPU smoke, а не подменять CPU tests; Windows с реально доступным GPU — обязательная проверка перед демонстрацией.
- Simulation.Core: WorldState, Scenario, Command, fixed-step clock, motion integrator, AABB/geometry, collision/limits policy, objective/scoring, snapshot, replay. Явные единицы SI-like (метры, секунды, м/с), coordinate convention, handedness, оси (Y up), row/column-vector convention, матричный порядок. Не смешивать OpenGL upload convention и System.Numerics; преобразования тестировать на известных точках и на GPU.
- Simulation.OpenGL: window/input, shaders, mesh buffers/VAO/VBO, camera, model/view/projection, depth testing, render loop, viewport/aspect ratio, resize, HUD, resource disposal. OpenGL renderer не источник истинного положения объектов. GLSL compile/link errors и missing context выводятся явно, не скрываются fallback-скриншотом.
- Simulation.Scenarios: загрузка/валидация JSON, версия, sample scenario; finite numbers, positive sizes, bounds, непересекающиеся исходные объекты, достижимость цели хотя бы одним проверенным маршрутом; reject invalid config.
- Simulation.Tests: математические, state machine, deterministic replay, geometry/constraints tests; integration smoke реально открывает окно/рендерит кадры при доступном GL. Evidence хранить исходники, точные команды, фактические кадры/видео, настройки и результаты.
- P1 network: localhost authoritative server владеет симуляцией, клиент отправляет input, получает snapshots, последовательность/ack, reject stale/out-of-order/invalid commands; без публичного сервера и real-time production guarantees. Транспорт WebSocket или TCP с обоснованием. P2 Unity adapter — использует существующее ядро там, где совместим target framework; при несовместимости отдельный DTO/process bridge или shared compatible core по ADR, не обещать прямой reuse до проверки. C++ расширение — отдельная небольшая матричная/геометрическая реализация с cross-language golden tests, не переписывать весь проект.

## 3. Математика и симуляция

Координаты: явно описать мировые, локальные и camera/view пространства; определить pivot и связь рамы/тележки/троса/груза. Для каждого mesh world transform и world bounds, тест local → world → view → clip/NDC на известных входах; perspective projection, aspect, near/far; камера орбитальная/свободная, clamp pitch/distance, reset. Проверить resize и отсутствие деления на ноль при минимизации. Модель движения упрощённая кинематическая, без раскачивания/упругости/реальных нагрузок. Управление клавиатурой: перемещение по X/Z, подъём/опускание Y, сброс, pause; явно показать подсказки. Скорость ограничена по осям/норме согласно документированной политике; acceleration/stop — по фиксированному шагу и параметрам.

Fixed timestep (например 1/60 s, закрепить до реализации), accumulator и ограничение catch-up steps; overload policy (пауза/явное dropping wall time, без скрытой потери simulation ticks). Rendering interpolation опциональна, не меняет состояние. Commands привязаны к tick и последовательности; обработка одинакового input trace при 30/60/144 fps даёт одинаковый tick state (float tolerance только если обоснован; на одной версии runtime — стабильный canonical snapshot hash). Не заявлять bitwise cross-platform determinism без проверки.

Геометрия: axis-aligned boxes, проверка overlap (явная политика касания границы), swept AABB/axis-separated conservative stepping против tunneling при максимальной скорости; вращение камеры не меняет world collision. Если груз не вращается, это явное ограничение; не выдавать AABB за точную mesh collision. При препятствии сохранять последнюю допустимую позицию или двигаться до контакта по выбранной детерминированной политике; записать collision event один раз на контакт/переход, не каждый render frame. Проверить corner, границы, high-speed crossing, начальное пересечение, no tunneling. Рабочая зона, высота, forbidden zones и цель проверяются в ядре. Цель требует full containment, не только центр.

## 4. Учебные сценарии, состояние и оценка

Состояния Ready → Running ↔ Paused → Completed/Failed → Reset/Ready. Tick и simulation time идут только Running; terminal states не принимают movement; reset очищает world, score, replay buffer и события. Данные сценария: scene bounds, start/goal/obstacles, speed/height limits, time limit, success dwell ticks, scoring weights, initial state, version. 
- Basic exercise: перемещение груза к цели без контакта, подсказки управления; scripted golden trajectory и ручной маршрут.
- P1: узкий проход, ограничение высоты, запретная зона, альтернативные маршруты, усложнение без изменения ядра.
- Ошибки: collision/forbidden entry/limit attempt/time exceeded; события имеют type, tick, object, position, reason; не считать многократно один контакт, чётко определить границы эпизода. Penalties и score зафиксированы в сценарии, clamp score >= 0, результат объясним (компоненты оценки, время, количество эпизодов). В P0 forbidden movement блокируется и фиксируется как ошибка; определить, какие нарушения fatal, а какие позволяют продолжать. Никакого автоматического «годен оператор» для реального оборудования.
- Replay: header (scenario version/hash, engine version, tick rate, initial state/hash), input sequence с tick, terminal result, checkpoints. Loader валидирует порядок/пределы команд, отказывается от несовместимой версии; replay выполняет ядро без UI, сравнивает expected vs actual checkpoints, итоговый статус и score. Повреждённый trace даёт явную ошибку; replay не подменяет реальный live demo.
- UX: HUD показывает цель, состояние, время, штрафы, скорость/высоту, подсказки; камера и видимость препятствий; цвет не единственный индикатор ошибок (текст/значок), resize, пауза, restart и итоговый экран с пояснениями. Demo видео 60–120 секунд: start → ошибка → корректный маршрут → completion → replay/результат.

## 5. Инварианты и проверяемые сценарии

I01: все координаты/скорости конечны; невалидный сценарий/команда отклоняется. I02: положение груза в границах, движение не пересекает запрещённое препятствие. I03: snapshot не мутируется renderer, input не обходит constraints. I04: одна команда применяется не более одного раза в заданном tick; порядок определён. I05: fixed-step motion не зависит от render frame rate. I06: state transitions легальны, pause/terminal не изменяют положение и score. I07: ошибки и completion вычисляются из ядра, а не из UI, нет двойного штрафа за один эпизод. I08: replay проверяемый, несовместимые версии отклоняются. I09: resources освобождаются, lifecycle GL ошибок видим. P1 I10: только server authoritative; rejected input не меняет состояние, reconnect resync, bounded queues.

| ID | Сценарий | Критерий приёмки |
|---|---|---|
| TS01 | Local/world/view/projection, parent transforms | Golden points совпадают с независимо рассчитанными координатами (явный tolerance); CPU и GPU convention smoke подтверждены |
| TS02 | Один input trace при разных render schedules | 30/60/144 FPS и jitter: одинаковый terminal state, tick count/checkpoints, score при одинаковых simulation ticks; overload отдельно |
| TS03 | Рабочие границы, высота, скорость | Overshoot/clamp по всем осям, invalid NaN/Infinity/negative params reject; no out-of-bounds |
| TS04 | AABB и swept collision | separated/touching/overlap/corner/high-speed fixtures дают ожидаемый результат |
| TS05 | Движение сквозь препятствие/forbidden zone | Не пересекает, сохраняет legal position, один event на contact episode, повторное касание регистрируется отдельно |
| TS06 | Полное упражнение | Golden trajectory завершается Completed, full containment + dwell, ожидаемый score/time; частичное попадание не засчитывается |
| TS07 | Ошибки/штрафы/timeout | Предсказанные penalties, score floor, timeout/fatal state; нет начисления после terminal |
| TS08 | Pause/reset | Pause не тратит simulation ticks; reset восстанавливает initial hash, score/events/replay, повторный запуск корректен |
| TS09 | Запись и replay | Один и тот же valid trace → одинаковые checkpoints/result; modified/truncated/version-mismatch rejected или discrepancy reported |
| TS10 | P1: сетевое взаимодействие | Реальные localhost server + 2 clients; stale/duplicate/invalid input denied, disconnect/reconnect resync, monotonic snapshots; измерить delay без production claims |

Дополнительные GPU/manual smoke: shader compile/link, draw visible scene with depth/perspective, known position screenshot, camera movement, resize/minimize/restore, repeated start/close without resource errors, HUD updates from snapshot. Windows запуск проверить на реальном устройстве с GL context, зафиксировать OS/GPU/driver/GL version, команды, screenshot/video. Linux проверить при наличии Mesa/context; Xvfb/software renderer маркировать, не эквивалент аппаратной проверке. Никаких fake screenshots как evidence.

## 6. Этапы и приёмка

| Этап | Результат | Gate |
|---|---|---|
| P0.1 | ADR, scenario JSON schema, coordinate convention, core skeleton, golden fixtures | Scenario validation PASS; TS01 math independent golden examples, invalid inputs rejected; define constraints/tolerances/scoring before tests |
| P0.2 | Fixed-step core, motion/collision, state/scoring | TS02–08 и I01–I07 PASS в headless xUnit; collision/goal negative tests действительно ловят намеренную ошибку; golden trajectory reproducible |
| P0.3 | OpenTK rendering, camera/input/HUD, real exercise | Реальный Windows OpenGL smoke с video/скриншотом, управление и завершение/ошибка/пауза/reset работают; TS01 GPU convention verified; unsupported platform recorded |
| P0.4 | Replay, evidence, runbook | TS09 PASS; записанный реальный сеанс воспроизводится без UI, hash/score совпадают; README с версиями, clean build/run/test, limitations и 2–3 minute walkthrough |
| P1.1 | 2+ дополнительных упражнения и улучшения UX | Новые сценарии снезависимыми эталонными routes, negative cases, не ломают P0; объективная проверка корректности scoring |
| P1.2 | Local authoritative networking | TS10/I10 PASS реальными процессами, bounded latency sample, no claims of multiplayer scalability |
| P2 | Unity adapter / C++ geometry slice | Отдельный ADR, shared contract/golden tests, подтверждённая сборка и запуск; только после P0 и при новом доказательстве компетенции |

## 7. Планируемая структура и воспроизводимость

README.md; src/Simulation.Core/; src/Simulation.OpenGL/; src/Simulation.Scenarios/; scenarios/basic.json; docs/{coordinate-system,architecture,exercise-rules}; tests/; evidence/; solution, global.json и закреплённые зависимости. После реализации документировать фактические команды dotnet restore/build/test/run, replay CLI и Windows smoke; запуск без внешнего backend, без скачивания моделей/ассетов на runtime. CI: headless core/math/replay на Windows/Linux, optional software GL smoke отдельно от actual hardware verification. Проверять лицензии зависимостей/ассетов; использовать procedural primitives. Не изменять существующие проекты.

## 8. Definition of Done

P0.1–P0.4 PASS, фактическая интерактивная демонстрация и воспроизводимые тесты TS01–09, доказательства привязаны к SHA/версиям/командам; ограничения модели и оборудования явно видны. Независимый Codex reviewer ищет ошибки в матричных конвенциях, timestep, tunneling, state transitions, scoring, replay, OpenGL lifecycle; критические замечания исправлены, непройденная проверка блокирует готовность. Автор способен объяснить model/view/projection, fixed timestep, AABB/swept collision и ограничения симуляции без помощи агента. В README — путь reviewer: demo video → core algorithms → test/evidence → ограничения; индекс портфолио обновлять только после подтверждения. Не отправлять письма автоматически. 
