# Disposable PostgreSQL smoke · 2026-12-05 UTC

## Result

The P0 schema migration, deterministic fixture, and invariant queries ran against a fresh disposable PostgreSQL database. Server version: `16.15 (Debian 16.15-1.pgdg13+2)`. The container used image `postgres:16`, `--network none`, no published ports, and an anonymous Docker data volume removed with the `--rm` container. The application/API was not started.

Source files copied from this project before execution:

- `sql/001_p0.sql`
- `sql/002_fixture.sql`
- `sql/invariants.sql`

## Commands

The database container was started with:

```sh
docker run -d --rm --name pharmacy-p0-postgres --network none \
  -e POSTGRES_DB=pharmacy -e POSTGRES_USER=postgres \
  -e POSTGRES_HOST_AUTH_METHOD=trust postgres:16
```

Then the SQL files were copied into that container and executed in order:

```sh
docker cp /tmp/pharmacy-p0-sql/001_p0.sql pharmacy-p0-postgres:/tmp/001_p0.sql
docker cp /tmp/pharmacy-p0-sql/002_fixture.sql pharmacy-p0-postgres:/tmp/002_fixture.sql
docker cp /tmp/pharmacy-p0-sql/invariants.sql pharmacy-p0-postgres:/tmp/invariants.sql
docker exec pharmacy-p0-postgres psql -U postgres -d pharmacy -X -v ON_ERROR_STOP=1 -f /tmp/001_p0.sql
docker exec pharmacy-p0-postgres psql -U postgres -d pharmacy -X -v ON_ERROR_STOP=1 -f /tmp/002_fixture.sql
docker exec pharmacy-p0-postgres psql -U postgres -d pharmacy -X -v ON_ERROR_STOP=1 -f /tmp/invariants.sql
```

The migration created the expected tables and indexes. The fixture inserted two pharmacies, three products, four stock rows, and one test-control row. Each of the five invariant queries returned `0 rows`.

The SQL was run by PostgreSQL; it was not a mock. The checks establish schema/fixture validity and the invariants in the initial fixture only. They do not establish HTTP behavior, Npgsql connectivity, transaction rollback, concurrent requests, TTL races, restart behavior, or Postman/Newman acceptance.

## Remaining P0 runtime gate

A normal reference API restore/build remains blocked because Npgsql 10.0.0 is not available in the local NuGet sources. The successful `OfflineBuild=true` compiles the API surface without the runtime Npgsql package and cannot start the database-backed API. See [continuation record](continuation-2026-12-05.md).
