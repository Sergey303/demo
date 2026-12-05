# Training Simulator

Учебная 3D-игра на C# и OpenGL. Задача — провести груз через условный склад и полностью остановить его в целевом объёме. В репозитории три упражнения, трассы прохождения, запись повтора и локальный TCP-режим. Все размеры и штрафы условны.

**Проверено 5 декабря 2026:** полная Release-сборка OpenTK 4.9.4, 10/10 xUnit, реальный OpenGL 4.5 smoke под Xvfb/Mesa, четыре кадра с проверкой хешей и replay, отдельный TCP server/client — PASS. [Доказательства и ограничения](EVIDENCE.md). Это программный рендеринг llvmpipe на Linux; Windows GPU и ручное интерактивное прохождение отдельно не подтверждены.

![Реальный кадр тренажёра: упражнение завершено](evidence/graphics/completed.png)

[Старт](evidence/graphics/ready.png) · [Пауза после столкновения](evidence/graphics/collision-paused.png) · [Матрица и глубина](evidence/graphics/shader-depth-probe.png).

## Сборка и запуск

.NET SDK 10, OpenTK 4.9.4, OpenGL 3.3 core или новее. Для тестов используются xUnit 2.9.3 и Microsoft.NET.Test.Sdk 17.12.0. Сборка с нуля требует доступного источника пакетов или заранее подготовленного кэша. Графика состоит из процедурных примитивов и растровых глифов из кода проекта.

```sh
dotnet restore TrainingSimulator.sln
dotnet build TrainingSimulator.sln -c Release --no-restore
dotnet test TrainingSimulator.sln -c Release --no-build
dotnet run --project src/Simulation.OpenGL -c Release --no-build -- play basic basic.replay.json
dotnet run --project src/Simulation.OpenGL -c Release --no-build -- verify basic basic.replay.json
```

Окно без параметров открывает `basic`. Можно указать `aisle` или `restricted`. Внешний сценарий передаётся как путь к JSON с соседним `*.route.json`. Для записи укажите путь вторым параметром после имени упражнения. По завершении или тайм-ауту запись сохраняется в этот файл. `verify` воспроизводит её без окна, сверяет контрольные точки и печатает итоговое состояние.

| Клавиши | Действие |
| --- | --- |
| Enter | Старт и пауза / продолжение |
| P / R | Пауза / продолжение и сброс упражнения |
| A / D, W / S | −X / +X, −Z / +Z |
| Q / E | Опускание / подъём |
| Стрелки, − / =, C | Орбита, дистанция, сброс камеры |
| Esc | Выход |

Для проверки без NuGet и графики укажите любой существующий локальный каталог как источник. Пакеты для этого проекта не нужны. TS10 дополнительно требует разрешения на TCP loopback.

```sh
mkdir -p artifacts/empty-feed
dotnet restore tests/offline --source artifacts/empty-feed -m:1 -nr:false -p:NuGetAudit=false
dotnet build tests/offline -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet tests/offline/bin/Release/net10.0/OfflineChecks.dll
python3 -B tests/test_verify_frames.py -v
```

## Маршрут для ручной приёмки

1. Запустите `play basic basic.replay.json`. Нажмите Enter и держите D, пока HUD не покажет столкновение с ящиком и счёт 90. Остановите упражнение клавишей P и поверните камеру стрелками.
2. Сбросьте R. Нажмите Enter. Держите W около секунды, D около 2,7 секунды и S около секунды. Сверяйте положение с бирюзовой площадкой. Отпустите клавиши, когда груз целиком окажется между её стойками. HUD покажет Completed и итог.
3. Закройте окно и запустите `verify basic basic.replay.json`. Покажите итог и хеш, затем откройте сертификат траектории и тест TS09.

## Маршрут для собеседования

- TS01 и `Transforms.cs` показывают перевод локальной точки через родителя, камеру и перспективу. Объясните, почему `transpose=false` передаёт GLSL нужную матрицу и что проверяют два пикселя GPU-пробы.
- `World.Step`, `Box.Crosses` и TS02/TS04 показывают 60 Гц, ограничение догоняющих шагов, расширение AABB и пересечение интервалов. Разберите касание угла и переход между эпизодами штрафов.
- `Replay.Verify` проверяет версии, хеши сценария и начального состояния, допустимость команд, хеши контрольных точек и итог. TS09 проверяет JSON round trip и отклонение несовместимой версии, усечения, ошибочного счёта, изменённого финального хеша и дублированной команды. Хеши проверяют воспроизводимость состояний и не подтверждают, кто создал запись. `Authority` и TS10 показывают, где сервер атомарно принимает очередной tick и как клиент повторно получает состояние.
- Откройте [правила и координаты](docs/DESIGN.md) и [журнал проверок](evidence/STATUS.md) для границ модели и статуса приёмки.

## Local TCP

Запустите в двух терминалах после сборки. Второе окно может подключиться к тому же адресу. Enter передаёт команды от данного окна, повторный Enter оставляет окно наблюдателем. Клиент начинает с актуального снапшота. Для перезапуска упражнения перезапустите сервер.

```sh
dotnet run --project src/Simulation.OpenGL -c Release --no-build -- server basic 47077
dotnet run --project src/Simulation.OpenGL -c Release --no-build -- connect basic 47077
```

## Графическая приёмка

Соберите Release и выполните `bash evidence/run-smoke.sh artifacts/my-gl-run` на Linux с Xvfb, GLX и Mesa. На Windows или Linux с рабочим дисплеем запустите команды ниже. Выходной каталог должен быть свежим. Смоук создаёт настоящее окно, рисует кадры через GLSL, проверяет перспективу и depth test в back buffer, затем делает снимки готового упражнения, ошибки/паузы и завершения после поворота камеры и resize.

```sh
dotnet run --project src/Simulation.OpenGL -c Release --no-build -- smoke basic artifacts/my-gl-run
dotnet run --project src/Simulation.OpenGL -c Release --no-build -- verify basic artifacts/my-gl-run/session.replay.json | python3 evidence/verify_frames.py artifacts/my-gl-run
```

Для аппаратной приёмки повторите ручной маршрут, включая минимизацию/восстановление и два последовательных запуска с закрытием. Запишите 60–120 секунд, приложите версию ОС, драйвера, GL/GLSL, vendor/renderer из команды, SHA, stdout, четыре PPM и JSON. Данные Xvfb и результаты аппаратного запуска храните отдельно. Для двухпроцессного TCP-прогона сначала соберите `tests/offline` в Release и запустите `bash evidence/run-network.sh`.

Состояние приёмки приведено в [evidence/STATUS.md](evidence/STATUS.md).
