#!/bin/sh
set -eu
export ConnectionStrings__Default="Host=${PGHOST:?};Port=${PGPORT:-5432};Database=${PGDATABASE:?};Username=${PGUSER:?};Password=${PGPASSWORD:?}"
export ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=ServiceBooking.Persistence
export Booking__EnableDemoPhoneAuth=true Booking__RestrictDemoPhones=true Booking__EnableLocalWebhookReceiver=true
export Booking__WebhookUrl=http://127.0.0.1:8081/internal/demo-webhook
export AppForge__Email__Mode=Smtp AppForge__Email__Smtp__Host=127.0.0.1 AppForge__Email__Smtp__Port=1 AppForge__Email__Smtp__From=booking@example.invalid AppForge__Email__Smtp__EnableSsl=true
export Cors__AllowedOrigins__0=https://localhost
export Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Warning
export ForwardedHeaders__KnownProxies__0=127.0.0.1
export AppForge__Auth__CodeDigestKey="${AUTH_DIGEST_KEY:?}"
attempt=0
until dotnet /migrator/ServiceBooking.Persistence.Migrator.dll; do
  attempt=$((attempt+1))
  [ "$attempt" -lt 12 ] || exit 1
  sleep 5
done
cd /app
dotnet ServiceBooking.Persistence.dll &
api=$!
trap 'kill "$api" 2>/dev/null || true' EXIT
nginx -g 'daemon off;' &
edge=$!
trap 'kill "$api" "$edge" 2>/dev/null || true; exit 0' TERM INT
while kill -0 "$api" 2>/dev/null && kill -0 "$edge" 2>/dev/null; do sleep 2; done
kill "$api" "$edge" 2>/dev/null || true
exit 1
