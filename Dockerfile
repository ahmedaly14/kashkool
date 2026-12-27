# syntax=docker/dockerfile:1

# ---------- Angular client ----------
FROM node:20-alpine AS client-build
WORKDIR /client
COPY client/package.json ./
RUN npm install --no-audit --no-fund
COPY client/ ./
RUN npm run build

# ---------- ASP.NET Core API ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api-build
WORKDIR /src
COPY src/Kashkool.Domain/Kashkool.Domain.csproj src/Kashkool.Domain/
COPY src/Kashkool.Application/Kashkool.Application.csproj src/Kashkool.Application/
COPY src/Kashkool.Infrastructure/Kashkool.Infrastructure.csproj src/Kashkool.Infrastructure/
COPY src/Kashkool.Api/Kashkool.Api.csproj src/Kashkool.Api/
RUN dotnet restore src/Kashkool.Api/Kashkool.Api.csproj
COPY src/ src/
RUN dotnet publish src/Kashkool.Api/Kashkool.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Single image: API + client ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
# SkiaSharp (used by the PDF generator) needs fontconfig at runtime.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=api-build /app/publish ./
COPY --from=client-build /client/dist/kashkool-client/browser ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Kashkool.Api.dll"]
