# Время — ServiceBooking

MVP онлайн-записи: календарь бизнеса, индивидуальные и групповые занятия, запись и отмена, кабинеты владельца и клиента, HTTP webhook.

[Публичное демо](https://communities-repair-roman-eating.trycloudflare.com) — временный HTTPS-адрес. Только вымышленные данные: номер +1000 и семь цифр, код 0000, без SMS.

## Запуск

Целевая серверная ОС: Ubuntu 24.04 LTS x86-64. Требуются .NET 10 SDK, Node.js 22.12+ или 24 LTS, npm, Docker Engine и Compose v2.

Полная инструкция: [deployment/README.md](deployment/README.md). Для запуска доступ к генератору AppForge не нужен.

## Архитектура

ASP.NET Core, EF Core, PostgreSQL, React, TypeScript, PrimeReact, React Query. Сгенерированные исходники в generated/, бизнес-логика в manual/, интерфейс в client/. Подробнее: MODEL.md, API-PLAN.md, TECH-REVIEW.md.

## Проверки

14 API-интеграционных проверок; [10/10 браузерных проверок](verification/browser-final.txt) после последних UX-изменений. Сценарии видеоприёмки: VISUAL-ACCEPTANCE.md; [видеозаписи Full HD и mobile](verification/videos/README.md), 16/16 сценариев успешно.

## ИИ и время

ChatGPT GPT-6.2 использовался для анализа, реализации, тестирования и документации. AppForge — для детерминированной генерации модели, контрактов и клиентских bindings. Точное активное время отдельно не измерялось.

## Ограничения

Авторизация демонстрационная, webhook направляется на локальный HTTP-приёмник, публичный HTTPS-туннель временный. Не предназначено для production. См. DEMO.md.
