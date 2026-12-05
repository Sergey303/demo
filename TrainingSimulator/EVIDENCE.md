# Приёмка тренажёра

Дата: 2026-12-05. .NET SDK 10.0.112, OpenTK 4.9.4. Учебная условная модель склада.

| Проверка | Результат |
| --- | --- |
| Полная Release-сборка | PASS, без ошибок и предупреждений |
| xUnit TS01–TS10 | 10/10, 0 skipped |
| Реальный OpenGL smoke | PASS, Mesa 25.2.8, OpenGL 4.5 Core, llvmpipe |
| Четыре кадра, пиксели и shader depth probe | PASS |
| Связь записи прохождения с кадрами и финальным снапшотом | PASS |
| Отдельные TCP server/client процессы | PASS |

## Демонстрация

![Упражнение завершено](evidence/graphics/completed.png)

[Старт](evidence/graphics/ready.png) · [Столкновение и пауза](evidence/graphics/collision-paused.png) · [GL probe](evidence/graphics/shader-depth-probe.png). PNG получены преобразованием оригинальных PPM; хеши в [report.json](evidence/graphics/report.json) относятся к PPM, не PNG. [Запись](evidence/graphics/session.replay.json). Оригинальные кадры сжаты gzip рядом; распаковка без изменения байтов.

## Воспроизведение

- `dotnet build TrainingSimulator.sln -c Release`
- `dotnet test TrainingSimulator.sln -c Release --no-build`
- `bash evidence/run-smoke.sh artifacts/gl-acceptance`
- `dotnet build tests/offline -c Release`
- `bash evidence/run-network.sh 47079`

[Руководство](README.md) · [Тесты](tests/AcceptanceTests.cs) · [Дизайн](docs/DESIGN.md).

## Границы

Это реальный графический запуск с программным рендерером Linux, не аппаратная Windows GPU-приёмка. Автоматизированное упражнение не заменяет ручную проверку клавиатуры и жизненного цикла окна. Эти проверки остаются открытыми. Не заявляется промышленный тренажёр или полное прохождение всех gates.

## Локальные идентификаторы захвата

- training-build: `sha256:e87ccbfa09f91eeb1081974cea03f97eeddcd197ad6d25ec3d8ded250066ce6a`, exit 0.
- training-tests: `sha256:c24b7d83a0f52710cae7e87465e23f1deb140322271cb965597163a688d6aaf2`, exit 0.
- training-smoke: `sha256:031aa299e9246239ec9f6477ccfbb13e4c597155c16b1ab16d8d91641fdc65be`, exit 0.
- training-network: `sha256:f61a177378921c2dddea2022d963553732721e8eb852577ff67ef91867c17dd0`, exit 0.

Идентификаторы относятся к локальному журналу приёмки; исходный запуск воспроизводится командами выше.
