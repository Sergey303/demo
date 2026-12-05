# Проверки P0

Python 3.12 и .NET 10 SDK. Команды из корня PharmacyReserve.

```sh
python3 tests/validate_docs.py
dotnet run --project tests/protocol -p:NuGetAudit=false -p:RestoreSources=/tmp/pharmacy-offline
```

Создайте пустой локальный каталог `/tmp/pharmacy-offline` для проверки без загрузки пакетов. Первый скрипт проверяет локальную структуру OpenAPI, используемое подмножество JSON Schema и DI. Он не заменяет полный внешний OpenAPI/BPMN XSD validator. Второй непосредственно вызывает production-код парсера, HTTP reply и effective expiry без БД.

## Живой тест

Предусловия — .NET 10, Npgsql 10.0.0 доступен в локальном источнике NuGet, PostgreSQL и клиент psql, пустая disposable БД. Использовать тот же пользователь БД для приложения и инспекции SQL. Сценарии управляют локальным процессом и очищают таблицы. Suite использует локальные 5080/5081. Значения ниже обозначают локальную конфигурацию без учётных данных.

```sh
dotnet build reference-api -p:NuGetAudit=false -p:RestoreSources=/path/to/local-nuget-feed
export PHARMACY_DISPOSABLE=YES
export PHARMACY_DB='<строка Npgsql для disposable DB>'
export PHARMACY_PSQL_DSN='<URI или conninfo той же disposable DB>'
psql "$PHARMACY_PSQL_DSN" -X -v ON_ERROR_STOP=1 -f sql/001_p0.sql -f sql/002_fixture.sql
python3 tests/http_postgres.py
psql "$PHARMACY_PSQL_DSN" -X -v ON_ERROR_STOP=1 -f sql/invariants.sql
```

Каждый RUN в stdout означает начало сценария. Сообщение о завершении появляется после CR-01 при отсутствии исключений. SQL-сверка после каждого сценария требует ноль строк во всех выборках. Ручной вызов `psql -f sql/invariants.sql` выводит расхождения для разбора. Укажите одну и ту же disposable БД в обоих параметрах. Suite настраивает TEST и генерирует отдельные конфигурационные токены сам. Для ручного запуска задать `Profile=TEST`, `Database`, `Credentials__buyer-a`, `Credentials__buyer-b`, `Credentials__clerk-1`, `Credentials__clerk-2`, `Credentials__test-operator`, затем `dotnet run --project reference-api`. Health `GET /ready` на публичном listener отдаёт 204 после миграции и подключения, 503 при недоступной БД.

Для Postman/Newman загрузить [коллекцию](../postman/p0.collection.json) и [среду](../postman/local.environment.json), подставить локальные токены тестового запуска. Коллекция сбрасывает fixture первым запросом. Живой suite ./http_postgres.py проверяет подмножество схем OpenAPI, PR01–PR12 и CR-01, SQL, рестарт и контролируемый lock wait.

Для smoke-контракта на работающем disposable TEST (операция reset очищает набор) используйте `newman run postman/p0.collection.json -e postman/local.environment.json` с локальной копией переменных среды и настроенными тестовыми credentials. Коллекция проверяет статусы и базовые схемы; финальный контроль OpenAPI и инвариантов ведёт HTTP/SQL suite.
