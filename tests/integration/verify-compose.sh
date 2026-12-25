#!/bin/sh
set -eu

for port in 8081 8082; do
    curl --fail --silent --show-error "http://127.0.0.1:$port/health/live" > /dev/null
    curl --fail --silent --show-error "http://127.0.0.1:$port/health/ready" > /dev/null
done

for port in 5173 5174; do
    curl --fail --silent --show-error "http://127.0.0.1:$port/" > /dev/null
done

curl --fail --silent --show-error "http://127.0.0.1:1411/.well-known/openid-configuration" |
    grep -F '"issuer":"http://localhost:1411"' > /dev/null

docker compose exec -T db sh -eu -c '
    check_connection() {
        PGPASSWORD="$1" psql -h 127.0.0.1 -U "$2" -d "$3" -v ON_ERROR_STOP=1 -c "SELECT 1" > /dev/null
    }

    check_denied() {
        if result=$(PGPASSWORD="$1" psql -h 127.0.0.1 -U "$2" -d "$3" -c "SELECT 1" 2>&1); then
            echo "Fehler: Fremdzugriff auf Datenbank möglich." >&2
            exit 1
        fi
        case "$result" in
            *"permission denied for database"*"does not have CONNECT privilege"*) ;;
            *) echo "Fehler: Verbindung nicht wegen fehlender Berechtigung verweigert." >&2; exit 1 ;;
        esac
    }

    check_connection "$VERWALTUNG_DB_PASSWORD" savary_verwaltung savary_verwaltung
    check_connection "$PFLEGEDOKU_DB_PASSWORD" savary_pflegedoku savary_pflegedoku
    check_denied "$VERWALTUNG_DB_PASSWORD" savary_verwaltung savary_pflegedoku
    check_denied "$PFLEGEDOKU_DB_PASSWORD" savary_pflegedoku savary_verwaltung
'

echo "Compose- und Datenbankprüfungen erfolgreich."
