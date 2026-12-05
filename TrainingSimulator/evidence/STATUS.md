> Актуальный результат: [полная сборка, xUnit, OpenGL smoke и TCP](../EVIDENCE.md). Ниже сохранены исторические проверки и прежние блокеры.

# Проверки на 2026-12-05

### Геометрия маркера цели

`GoalMarker.Pad` ограничивает высоту площадки значением 0.05, десятой частью высоты комнаты и зазором под грузом в начальной позиции. При нулевом зазоре площадка пропускается. Стойки занимают углы внутри цели, имеют толщину не более 0.045 по каждой горизонтальной оси и высоту цели. `Scene.DrawWorld` ограничивает высоту полос половиной текущего зазора под грузом и пропускает полосы при нулевом зазоре.

TS01 загрузил из JSON комнату размером 0.004 и проверил положительные размеры, границы комнаты и отсутствие пересечения с начальным грузом. Высота площадки 0.0004 сначала не прошла на прежнем коде. После исправления прошли также случаи малого и нулевого зазора и проверки размеров и границ для basic, aisle и restricted. Геометрия маркера декоративная. Проверки пересечения относятся к начальной позиции груза, а отрисовка полос ожидает проверки OpenGL.

Офлайн-восстановление и Release-сборка `tests/offline` завершились с кодом 0, сборка с 0 предупреждений и 0 ошибок. TS01–TS09 вывели `PASS`, а TS10 вывел `TS10 FAIL: System.Net.Sockets.SocketException (13): Permission denied` при создании TCP-сокета (код выхода 1). Python-проверка кадров и обе проверки синтаксиса shell прошли. Офлайн-восстановление решения вернуло NU1101 для OpenTK, Microsoft.NET.Test.Sdk, xunit и xunit.runner.visualstudio. Smoke остановился на проверке наличия Release DLL OpenGL.

### Исправления после независимого ревью

База рабочего экспорта из `SOURCE_REVISION` — `98c31eb0e096070e99fb4f0ef553edc9c55b965a`.

| Замечание | Исправление и проверка |
| --- | --- |
| Фиксированная ближняя плоскость превышала дальнюю для малого сценария | `Transforms.RoomPerspective` ограничивает ближнюю плоскость долей диагонали комнаты. TS01 загрузил внешний сценарий и маршрут из JSON, проверил конечность матрицы и положение центра внутри объёма отсечения. PASS на CPU. |
| Кадр старта или продолжения засчитывал время до перехода | `TrainingWindow.OnUpdateFrame` и `FixedClock.AdvanceRunningFrame` пропускают интервал кадра перехода. TS08 проверил Ready → Running и Paused → Running с удерживаемым вводом, отсутствие тиков, движения и остатка времени, затем нормальное накопление двух половин шага. PASS. |
| Смоук принимал валидные кадры и отдельный валидный replay | `TrainingWindow.Capture` пишет канонический хеш снапшота, а `run-smoke.sh` передаёт JSON от `Replay.Verify` через CLI в `verify_frames.py`. Тест с синтетическими PPM принял результат совпадающей завершённой записи и отверг проверенную запись с тайм-аутом того же сценария. Проверены также отдельные несовпадения фазы, тика, счёта и хеша. PASS в `python3 -O`. |

Команды из `TrainingSimulator/`:

```sh
mkdir -p /tmp/training-review-fixes/empty-feed
export DOTNET_CLI_HOME=/tmp/training-review-fixes NUGET_SCRATCH=/tmp/training-review-fixes
dotnet restore tests/offline --source /tmp/training-review-fixes/empty-feed -m:1 -nr:false -p:NuGetAudit=false
dotnet build tests/offline -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet tests/offline/bin/Release/net10.0/OfflineChecks.dll
python3 -B tests/test_verify_frames.py -v
bash -n evidence/run-smoke.sh
dotnet restore TrainingSimulator.sln --source /tmp/training-review-fixes/empty-feed -m:1 -nr:false -p:NuGetAudit=false
bash evidence/run-smoke.sh /tmp/training-review-fixes/gl-smoke
```

Offline restore и Release build завершились с кодом 0, сборка без предупреждений и ошибок. TS01–TS09 прошли, общий код выхода 1 из-за `SocketException (13)` в TS10. Python выполнил один тест с кодом 0, синтаксис shell проверен с кодом 0. Restore решения завершился с кодом 1 и NU1101 для OpenTK и пакетов xUnit/SDK. Скрипт smoke завершился с кодом 1 на проверке наличия Release DLL.

Мутационные проверки подтвердили регрессии. Возврат фиксированной ближней плоскости вызвал исключение в TS01, учёт интервала по одной только конечной фазе вызвал ошибку TS08, а удаление сверки с replay провалило все пять отрицательных случаев Python. После отмены мутаций проверки снова прошли.

**P0 остаётся открытым.** Ожидаются сборка OpenTK, xUnit, реальный графический smoke и Windows GPU, ручной ввод и проверка жизненного цикла окна, видео и headless replay записанного интерактивного сеанса, а также независимая перепроверка исправлений.

### Повторная проверка 2026-12-05

**P0 не завершён.** Повторная Release-сборка локальных проверок прошла с 0 ошибками и 0 предупреждений. SHA `98c31eb0e096070e99fb4f0ef553edc9c55b965a` из `SOURCE_REVISION` относится к базе рабочего экспорта. Повторная проверка включает локальные правки.

| Проверка | Результат |
| --- | --- |
| TS01–TS09, Release OfflineChecks | PASS. TS01 покрывает CPU-математику. TS09 прошёл после добавления проверки подмены финального checkpoint. |
| TS10, текущая песочница | BLOCKED. Прямой запуск Release DLL вернул код 1 после TS01–TS09. Песочница отклонила создание TCP socket до замера. Точный вывод .NET — `SocketException (13): Permission denied` (Linux `EACCES`). |
| TS01–TS10, запуск координатора | Прямой `docker exec` вне shell-песочницы Codex, `2026-12-05T10:35:39Z`, .NET SDK 10.0.112. Офлайн Release-сборка с 0 предупреждений и 0 ошибок, TS01–TS10 PASS. Одна пара конкурентных loopback-обменов заняла 1.131 мс. Это единичное локальное наблюдение без вывода о производительности. Двухпроцессный TCP-прогон остаётся открытым. [Сырой вывод координатора](coordinator-acceptance-2026-12-05.log). |
| Локальные пакеты | Стандартные каталоги `~/.nuget/packages` и `~/.local/share/NuGet/http-cache` отсутствуют. Переменные переопределения пусты. В `/usr/lib/dotnet`, `/opt` и `artifacts` поиск по именам не нашёл OpenTK, xUnit или Microsoft.NET.Test.Sdk. |
| Полный restore, сборка OpenGL, xUnit | BLOCKED, NU1101. Требуются OpenTK 4.9.4, Microsoft.NET.Test.Sdk 17.12.0, xUnit 2.9.3 и xunit.runner.visualstudio 3.0.2. Запуск smoke остановился на проверке наличия Release DLL. |
| Xvfb / X11 | BLOCKED. `XOpenDisplay(NULL)` вернул NULL под Xvfb. DISPLAY, WAYLAND_DISPLAY и /dev/dri отсутствуют в исходной среде оболочки. |
| SDL2 offscreen / Mesa | Создан отдельный программный контекст, OpenGL 4.5 core, GLSL 4.50, vendor Mesa, renderer llvmpipe (LLVM 20.1.2, 256 bits). Проба подтверждает создание программного offscreen-контекста SDL2. Приёмка кадров OpenGL приложения остаётся заблокированной. |
| Frame verifier | До исправления `python3 -O` принимал заведомо неверный синтетический отчёт с `matrixDepthProbe=FAIL`. Теперь он завершается кодом 1. На временном синтетическом наборе оба режима Python приняли корректные данные и отвергли усечённый файл по хешу. Синтетические файлы удалены. |

Ubuntu 24.04.4 LTS x64, .NET SDK 10.0.112, MSBuild 18.0.11, .NET runtime 10.0.12, Python 3.12.14. Пакеты Xvfb и xserver-common — `2:21.1.12-1ubuntu1.6`, Mesa EGL/GLX/DRI — `25.2.8-0ubuntu0.24.04.2`, SDL2 — `2.30.0+dfsg-1ubuntu3.1`. GLFW как системный пакет не найден. Прямые привязки к X11/GLX требуют доступного дисплея. SDL2 offscreen даёт программный контекст без интерактивного окна. Замена оконного слоя потребовала бы проверки зависимостей, ввода и жизненного цикла окна на Windows и Linux. Для заявленной приёмки сохранён OpenTK.

Команды свежего повтора из `TrainingSimulator/`:

```sh
mkdir -p artifacts/empty-feed artifacts/.local/dotnet-cli artifacts/.local/nuget-scratch
export DOTNET_CLI_HOME="$PWD/artifacts/.local/dotnet-cli"
export NUGET_SCRATCH="$PWD/artifacts/.local/nuget-scratch"
dotnet --version
dotnet restore tests/offline --source artifacts/empty-feed -m:1 -nr:false -p:NuGetAudit=false
dotnet build tests/offline -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet tests/offline/bin/Release/net10.0/OfflineChecks.dll
python3 -B tests/test_verify_frames.py -v
bash -n evidence/run-smoke.sh
bash -n evidence/run-network.sh
dotnet restore TrainingSimulator.sln --source artifacts/empty-feed -m:1 -nr:false -p:NuGetAudit=false
bash -x evidence/run-smoke.sh artifacts/local-gl-recheck
```

`dotnet --version` вывел `10.0.112`. Restore офлайн-проекта и Release-сборка вернули 0, сборка с 0 предупреждений и 0 ошибок. OfflineChecks вернул 1 после PASS для TS01–TS09 и отказа сокета в TS10. Python вернул 0 (1 тест, совпадение и 5 отрицательных случаев с синтетическими кадрами). Обе проверки `bash -n` вернули 0. Restore решения вернул 1 с NU1101 для всех четырёх перечисленных пакетов. Smoke вернул 1 на `test -f src/Simulation.OpenGL/bin/Release/net10.0/Simulation.OpenGL.dll`. Сверка реальных кадров приложения с проверенным replay остаётся заблокированной.

Отдельная проба программного контекста:

```sh
SDL_VIDEODRIVER=offscreen MESA_SHADER_CACHE_DISABLE=true python3 - <<'PY'
import ctypes as c

sdl = c.CDLL("libSDL2-2.0.so.0")
sdl.SDL_GetError.restype = c.c_char_p
sdl.SDL_CreateWindow.restype = c.c_void_p
sdl.SDL_GL_CreateContext.argtypes = [c.c_void_p]
sdl.SDL_GL_CreateContext.restype = c.c_void_p
sdl.SDL_GL_GetProcAddress.restype = c.c_void_p

def need(ok):
    if not ok:
        raise SystemExit(sdl.SDL_GetError().decode())

need(sdl.SDL_Init(32) == 0)
for attr, value in [(17, 3), (18, 3), (21, 1)]:
    need(sdl.SDL_GL_SetAttribute(attr, value) == 0)
window = sdl.SDL_CreateWindow(b"Capability probe", 0, 0, 320, 240, 10)
need(window)
need(sdl.SDL_GL_CreateContext(window))
get_string = c.CFUNCTYPE(c.c_char_p, c.c_uint)(sdl.SDL_GL_GetProcAddress(b"glGetString"))
for key in (0x1f00, 0x1f01, 0x1f02, 0x8b8c):
    print(get_string(key).decode())
sdl.SDL_Quit()
PY
```

Для P0 остаются сборка с закреплённым OpenTK и запуск xUnit, реальный OpenGL smoke и проверка его кадров, интерактивный Windows-прогон на GPU с клавиатурой, камерой, паузой, сбросом, изменением размера, минимизацией и повторным открытием, запись 60–120 секунд и headless-проверка replay этого сеанса. К доказательствам приложить версию ОС, драйвера, GL/GLSL, SHA, stdout, PPM и JSON. Независимое ревью остаётся условием приёмки. Отдельный двухпроцессный TCP-прогон относится к P1.

### Предыдущая проверка

Базовый SHA из `SOURCE_REVISION` — `98c31eb0e096070e99fb4f0ef553edc9c55b965a`. Экспорт рабочего каталога не содержит Git-объектов. Среда проверки — Ubuntu 24.04, SDK 10.0.112, runtime 10.0.12.

| Проверка | Результат |
| --- | --- |
| Сборка Core, Scenarios и OfflineChecks | PASS, 0 ошибок и предупреждений |
| TS01–TS09 через OfflineChecks | PASS для CPU-математики, трёх сценариев и replay. Для TS01 GPU часть ожидает графический запуск |
| Мутации TS05 / TS06 | PASS. Временное отключение барьеров и проверка только центра цели вызвали ожидаемые ошибки. Обе мутации отменены |
| TS10 через OfflineChecks | BLOCKED. Создание loopback TCP socket вернуло SocketException 13. Замер не состоялся |
| Restore из локального пустого источника | BLOCKED. NU1101 для OpenTK и пакетов xUnit/SDK |
| xUnit через dotnet test | BLOCKED, NU1101 для тестового SDK и пакетов xUnit |
| OpenTK smoke через Xvfb | BLOCKED до запуска приложения, NU1101 для OpenTK |
| Отдельная проверка X11 через XOpenDisplay под Xvfb | Соединение не установилось. GL renderer и версия не определены. Активный DISPLAY и /dev/dri отсутствовали |
| Windows аппаратный запуск, видео, ручная проверка клавиатуры и независимое ревью | Ожидают отдельной среды и исполнителя |

```sh
dotnet restore tests/offline --source /tmp -m:1 -nr:false
dotnet build tests/offline --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet tests/offline/bin/Debug/net10.0/OfflineChecks.dll
dotnet restore TrainingSimulator.sln --source artifacts/empty-feed -m:1 -nr:false
xvfb-run -a dotnet run --project src/Simulation.OpenGL --no-restore -p:UseSharedCompilation=false -m:1 -- smoke basic artifacts/gl-smoke
```

Кадры, видео и данные о задержке появятся в каталоге запуска после проверок на подходящей машине. Для Windows приложите вывод `dotnet --info`, модель GPU и версию драйвера, хеш записи, видеозапись и артефакты smoke. Для Linux укажите тип дисплея и строку renderer из фактического запуска.
