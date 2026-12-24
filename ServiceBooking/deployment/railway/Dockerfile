FROM node:22-bookworm-slim AS ui
WORKDIR /src
COPY client/ ./
RUN npm ci
RUN VITE_BOOKING_PUBLIC_DEMO=true npm run build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.targets ./
COPY manual/ manual/
COPY generated/backend/ generated/backend/
RUN dotnet publish generated/backend/ServiceBooking.Persistence.csproj -c Release -o /out/api
RUN dotnet publish generated/backend/DatabaseMigrator/ServiceBooking.Persistence.Migrator.csproj -c Release -o /out/migrator
FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends nginx && rm -rf /var/lib/apt/lists/*
COPY --from=build /out/api /app/
COPY --from=build /out/migrator /migrator/
COPY --from=ui /src/dist /usr/share/nginx/html/
COPY deployment/nginx.conf /etc/nginx/conf.d/booking.conf
RUN rm -f /etc/nginx/sites-enabled/default && sed -i 's/http:\/\/api:8080/http:\/\/127.0.0.1:8081/' /etc/nginx/conf.d/booking.conf
COPY deployment/railway/start.sh /start.sh
ENV ASPNETCORE_URLS=http://127.0.0.1:8081
EXPOSE 8080
ENTRYPOINT ["/bin/sh","/start.sh"]
