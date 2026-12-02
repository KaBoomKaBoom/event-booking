#!/bin/bash
# Runs once, on first container init, inside the shared PostgreSQL server. Creates one least-privilege
# role and database per business service so each service's database stays private
# (docs/implementation/13-docker-and-deployment.md "Compose topology": "one PostgreSQL server with
# isolated per-service databases" is the chosen alternative to four separate PostgreSQL containers).
# Schema itself is created only by each service's own EF Core migrations at startup, never here.
set -euo pipefail

create_service_database() {
  local db_name="$1"
  local db_user="$2"
  local db_password="$3"

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" <<-SQL
    CREATE USER "${db_user}" WITH PASSWORD '${db_password}';
    CREATE DATABASE "${db_name}" OWNER "${db_user}";
    REVOKE ALL PRIVILEGES ON DATABASE "${db_name}" FROM PUBLIC;
SQL
}

create_service_database "${CATALOG_DB_NAME}" "${CATALOG_DB_USER}" "${CATALOG_DB_PASSWORD}"
create_service_database "${BOOKING_DB_NAME}" "${BOOKING_DB_USER}" "${BOOKING_DB_PASSWORD}"
create_service_database "${PAYMENT_DB_NAME}" "${PAYMENT_DB_USER}" "${PAYMENT_DB_PASSWORD}"
create_service_database "${NOTIFICATION_DB_NAME}" "${NOTIFICATION_DB_USER}" "${NOTIFICATION_DB_PASSWORD}"
