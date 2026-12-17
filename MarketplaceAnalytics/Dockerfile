FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY server/Market.csproj server/packages.lock.json ./
RUN dotnet restore --locked-mode
COPY server/ ./
RUN dotnet publish --no-restore -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out ./
RUN mkdir /data && chown app:app /data
USER app
ENV ASPNETCORE_URLS=http://+:8080 MARKET_DB=/data/market.db
EXPOSE 8080
ENTRYPOINT ["dotnet","Market.dll"]
