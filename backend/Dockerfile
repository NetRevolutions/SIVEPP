# syntax=docker/dockerfile:1
# Imágenes de la API principal y del servicio interno. Contexto de build: raíz del repositorio.
#   docker build -f backend/Dockerfile --target api          -t sivepp-api .
#   docker build -f backend/Dockerfile --target orderservice -t sivepp-orderservice .

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /repo

# 1) Solo los archivos de proyecto: mientras no cambien las dependencias, el restore sale de la caché.
COPY global.json Directory.Build.props ./
COPY backend/src/Jarasoft.Api/*.csproj            backend/src/Jarasoft.Api/
COPY backend/src/Jarasoft.Application/*.csproj    backend/src/Jarasoft.Application/
COPY backend/src/Jarasoft.Contracts/*.csproj      backend/src/Jarasoft.Contracts/
COPY backend/src/Jarasoft.Domain/*.csproj         backend/src/Jarasoft.Domain/
COPY backend/src/Jarasoft.Infrastructure/*.csproj backend/src/Jarasoft.Infrastructure/
COPY backend/src/Jarasoft.OrderService/*.csproj   backend/src/Jarasoft.OrderService/
RUN dotnet restore backend/src/Jarasoft.Api \
 && dotnet restore backend/src/Jarasoft.OrderService

# 2) Código fuente.
COPY .editorconfig ./
COPY backend/src/ backend/src/

FROM build AS publish-api
RUN dotnet publish backend/src/Jarasoft.Api -c Release -o /out --no-restore /p:UseAppHost=false

FROM build AS publish-orderservice
RUN dotnet publish backend/src/Jarasoft.OrderService -c Release -o /out --no-restore /p:UseAppHost=false

# Base común de ejecución: sin SDK ni código fuente, con usuario sin privilegios.
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=40s --retries=6 \
  CMD curl -fsS http://localhost:8080/health || exit 1

FROM runtime AS orderservice
COPY --from=publish-orderservice /out .
ENTRYPOINT ["dotnet", "Jarasoft.OrderService.dll"]

FROM runtime AS api
COPY --from=publish-api /out .
ENTRYPOINT ["dotnet", "Jarasoft.Api.dll"]
