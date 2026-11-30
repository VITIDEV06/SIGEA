# syntax=docker/dockerfile:1
# =====================================================================
#  SIGEA · Imagen de producción (ASP.NET Core 10 sobre Linux)
#  Compilación en varias etapas: SDK para compilar, runtime ASP.NET para ejecutar.
# =====================================================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1) Restaurar dependencias (capa en caché mientras no cambien los .csproj)
COPY global.json SIGEA.sln ./
COPY src/SIGEA.Domain/SIGEA.Domain.csproj     src/SIGEA.Domain/
COPY src/SIGEA.Data/SIGEA.Data.csproj         src/SIGEA.Data/
COPY src/SIGEA.Business/SIGEA.Business.csproj src/SIGEA.Business/
COPY src/SIGEA.Web/SIGEA.Web.csproj           src/SIGEA.Web/
RUN dotnet restore src/SIGEA.Web/SIGEA.Web.csproj

# 2) Compilar y publicar
COPY src/ src/
RUN dotnet publish src/SIGEA.Web/SIGEA.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# curl solo para el HEALTHCHECK del contenedor
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Carpetas persistentes (volúmenes): datos privados y archivos subidos.
# La imagen corre con el usuario sin privilegios "app" (UID 1654) que trae la imagen oficial.
RUN mkdir -p /app/App_Data /app/wwwroot/uploads \
    && chown -R app:app /app/App_Data /app/wwwroot/uploads
USER app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    Sigea__CarpetaDatos=/app/App_Data \
    Sigea__RedirigirHttps=false \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "SIGEA.Web.dll"]
