# AutoAukcionai – vienas Docker atvaizdas: React svetainė + .NET API (Render talpinimui)

# 1. React svetainės kompiliavimas
FROM node:22 AS ui
WORKDIR /src/AuctionUi
COPY AuctionUi/package.json AuctionUi/package-lock.json ./
RUN npm ci
COPY AuctionUi/ ./
RUN npm run build

# 2. .NET API kompiliavimas
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY global.json ./
COPY AuctionApi/AuctionApi.csproj AuctionApi/
RUN dotnet restore AuctionApi/AuctionApi.csproj
COPY AuctionApi/ AuctionApi/
RUN dotnet publish AuctionApi/AuctionApi.csproj -c Release -o /app --no-restore

# 3. Galutinis atvaizdas: API patiekia ir React svetainę (wwwroot)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=ui /src/AuctionUi/dist ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production
USER $APP_UID
# Render nurodo prievadą PORT aplinkos kintamuoju
EXPOSE 10000
ENTRYPOINT ["sh", "-c", "exec dotnet AuctionApi.dll --urls http://0.0.0.0:${PORT:-10000}"]
