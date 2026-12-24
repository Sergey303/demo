# AppForge generated admin production package

Generated at UTC: 2026-12-24T10:03:58.7967115Z

## Source

- Spec: /workspace/demo/ServiceBooking/service-booking.md
- Spec SHA-256: c56e97e7625f9057d36b42ba5f26eaf1886afe438e0cc03ea09fad6575edb030
- Model: Service Booking
- Project: ServiceBooking.Persistence
- Runtime profile: production
- Generator: AppForge.MdToDomain 0.1.0

## Package structure

```text
backend/           Generated .NET backend, solution, preserved EF migration chain, and idempotent migration-chain SQL.
backend-contract/  Canonical backend-contract JSON artifacts.
frontend/          Generated TypeScript bindings and React/PrimeReact components/pages.
frontend-app/      Production Vite app and deployable static bundle under dist/.
deploy/            Self-contained single-VPS Docker Compose production preset.
manifest/          Package manifest and backend-contract generator config.
docs/              Package-local runbook and delivery notes.
```

## Verification

```powershell
dotnet build "/workspace/demo/ServiceBooking/generated/backend/ServiceBooking.Persistence.csproj"
Test-Path "/workspace/demo/ServiceBooking/generated/backend/ServiceBooking.slnx"
Test-Path "/workspace/demo/ServiceBooking/generated/backend/Migrations/AppForgeGeneratedMigrations.idempotent.sql"
Test-Path "/workspace/demo/ServiceBooking/generated/backend-contract/meta/domains.json"
Test-Path "/workspace/demo/ServiceBooking/generated/frontend/runtime/httpClient.ts"
Test-Path "/workspace/demo/ServiceBooking/generated/frontend-app/dist/index.html"
Test-Path "/workspace/demo/ServiceBooking/generated/deploy/production/docker-compose.production.yml"
Test-Path "/workspace/demo/ServiceBooking/generated/deploy/production/.env.production.example"
Test-Path "/workspace/demo/ServiceBooking/generated/manifest/package-manifest.json"
```

The package was generated from an explicit SpecPath. No fixture-specific project or assembly name is assumed by the pipeline.
