#!/bin/bash
# Prepara la base de datos para los contenedores. Es idempotente: se ejecuta en cada "docker compose up".
set -euo pipefail

# -I: QUOTED_IDENTIFIER ON (lo exigen los índices filtrados); -b: termina con error si falla el SQL.
# SQLCMDPASSWORD llega por variable de entorno, así la clave no aparece en la lista de procesos.
run() { /opt/mssql-tools18/bin/sqlcmd -S "$SQL_HOST" -U sa -C -I -b -l 30 "$@"; }

echo "1/3 Creando la base de datos SIVEPP (si no existe)"
run -Q "IF DB_ID(N'SIVEPP') IS NULL CREATE DATABASE SIVEPP;"

# Con un volumen existente, SQL Server acepta conexiones antes de terminar de recuperar SIVEPP.
for attempt in $(seq 1 30); do
  run -d SIVEPP -Q "SELECT 1" > /dev/null 2>&1 && break
  [ "$attempt" -eq 30 ] && { echo "SIVEPP no estuvo disponible a tiempo" >&2; exit 1; }
  sleep 2
done

echo "2/3 Aplicando el esquema"
run -d SIVEPP -i /database/01-schema.sql

echo "3/3 Configurando logins y permisos"
run -d SIVEPP -i /docker-sql/02-logins.sql

echo "Base de datos lista"
