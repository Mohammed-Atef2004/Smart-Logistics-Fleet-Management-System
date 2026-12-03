# syntax=docker/dockerfile:1

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore in its own layer so package downloads are cached across source edits.
COPY Backend/src/Domain/Domain.csproj Backend/src/Domain/
COPY Backend/src/Application/Application.csproj Backend/src/Application/
COPY Backend/src/Infrastructure/Infrastructure.csproj Backend/src/Infrastructure/
COPY Backend/src/API/API.csproj Backend/src/API/
RUN dotnet restore Backend/src/API/API.csproj

COPY Backend/ Backend/
RUN dotnet publish Backend/src/API/API.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
EXPOSE 8080

# The .NET 8+ runtime images ship a non-root "app" user.
USER app
ENTRYPOINT ["dotnet", "API.dll"]
