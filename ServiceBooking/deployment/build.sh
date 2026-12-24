#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
dotnet publish generated/backend/ServiceBooking.Persistence.csproj -c Release -o "$stage/publish"
VITE_BOOKING_PUBLIC_DEMO=true npm --prefix client run build
cp deployment/nginx.conf "$stage/"
cp -r client/dist "$stage/dist"
cp generated/backend/Migrations/AppForgeGeneratedMigrations.idempotent.sql "$stage/schema.sql"
docker build -t servicebooking-demo-api:1 -f deployment/Dockerfile.api "$stage"
docker build -t servicebooking-demo-edge:2 -f deployment/Dockerfile.edge "$stage"
docker build -t servicebooking-demo-db:1 -f deployment/Dockerfile.db "$stage"
