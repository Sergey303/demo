# Контейнерное демо (RDC-project)

Запущено 24 декабря 2026 г. в отдельных контейнерах PostgreSQL, ASP.NET Core, Nginx и Cloudflare Quick Tunnel. Данные хранятся в отдельном Docker volume. Внешний доступ — только к Nginx; БД, служебные маршруты и сгенерированная внутренняя админка наружу не публикуются.

Для запуска на другой машине:
1. Целевая ОС Ubuntu 24.04 LTS x86-64. Установить Docker Engine и Compose v2, .NET 10 SDK, Node.js 22.12+ или 24 LTS, зависимости клиента (npm ci в client/).
2. Создать deployment/.env со своими случайными значениями DB_PASSWORD (48 hex), AUTH_DIGEST_KEY (64 hex) и BOOKING_BIND_IP (по умолчанию 127.0.0.1). Не коммитить этот файл.
3. Из корня выполнить ./deployment/build.sh.
4. Выполнить docker compose --project-directory deployment -f deployment/compose.yaml up -d.
5. Локальный URL: http://127.0.0.1:18089 (при стандартном bind); для временного публичного HTTPS добавить профиль: docker compose --project-directory deployment -f deployment/compose.yaml --profile tunnel up -d tunnel.
6. Узнать публичный URL: docker compose --project-directory deployment -f deployment/compose.yaml logs tunnel. Он может измениться при перезапуске. Постоянный домен/HTTPS не настроены; при выключении машины сайт недоступен.
7. Остановить без удаления данных: docker compose --project-directory deployment -f deployment/compose.yaml --profile tunnel stop.

Публичный режим разрешает только тестовые номера формата +1000 и семь цифр; код 0000, без отправки SMS. Использовать исключительно вымышленные имена и бизнесы, не предназначено для реальных клиентов. Сессия демонстрационная; тестовые номера доступны любому посетителю. Локальный webhook callback получает HTTP и журналирует ID события; внешнего стороннего получателя нет. Не включать этот режим в реальном продукте.
