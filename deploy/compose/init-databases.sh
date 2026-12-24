#!/bin/sh
set -eu

psql --set ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres <<'SQL'
\getenv verwaltung_password VERWALTUNG_DB_PASSWORD
\getenv pflegedoku_password PFLEGEDOKU_DB_PASSWORD
CREATE ROLE savary_verwaltung LOGIN PASSWORD :'verwaltung_password';
CREATE ROLE savary_pflegedoku LOGIN PASSWORD :'pflegedoku_password';
CREATE DATABASE savary_verwaltung OWNER savary_verwaltung;
CREATE DATABASE savary_pflegedoku OWNER savary_pflegedoku;
REVOKE ALL ON DATABASE savary_verwaltung FROM PUBLIC;
REVOKE ALL ON DATABASE savary_pflegedoku FROM PUBLIC;
SQL
