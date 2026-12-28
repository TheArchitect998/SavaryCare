#!/bin/sh
set -eu

for endpoint in "http://localhost:5173/health/live" "http://localhost:5173/health/ready" \
    "http://127.0.0.1:8082/health/live" "http://127.0.0.1:8082/health/ready"; do
    curl --fail --silent --show-error "$endpoint" > /dev/null
done

for port in 5173 5174; do
    curl --fail --silent --show-error "http://127.0.0.1:$port/" > /dev/null
done

curl --fail --silent --show-error "http://127.0.0.1:1411/.well-known/openid-configuration" |
    grep -F '"issuer":"http://localhost:1411"' > /dev/null
curl --fail --silent --show-error "http://127.0.0.1:1411/.well-known/openid-configuration" |
    grep -F '"end_session_endpoint"' > /dev/null

session_status=$(curl --silent --show-error --output /dev/null --write-out '%{http_code}' \
    "http://localhost:5173/auth/session")
if [ "$session_status" != 401 ]; then
    echo "Fehler: Eine Sitzung ohne Anmeldung muss ueber den Web-Proxy mit HTTP 401 enden." >&2
    exit 1
fi

callback_response=$(curl --silent --show-error --output /dev/null --write-out '%{http_code} %{redirect_url}' \
    "http://localhost:5173/auth/signin-oidc?error=access_denied&state=invalid")
if [ "$callback_response" != "302 http://localhost:5173/?authError=callback" ]; then
    echo "Fehler: Ein ungueltiger OIDC-Callback muss ueber den Web-Proxy zum lokalen Callback-Fehler weiterleiten." >&2
    exit 1
fi

antiforgery_status=$(curl --silent --show-error --output /dev/null --write-out '%{http_code}' \
    "http://localhost:5173/auth/antiforgery-token")
if [ "$antiforgery_status" != 200 ]; then
    echo "Fehler: Der Anti-Forgery-Endpunkt muss ueber den Web-Proxy erreichbar sein." >&2
    exit 1
fi

if ! docker compose config --format json |
    python3 -c 'import json,sys; sys.exit(bool(json.load(sys.stdin)["services"]["verwaltung-api"].get("ports")))'; then
    echo "Fehler: Der Verwaltungs-Backend-Port ist auf dem Host veroeffentlicht." >&2
    exit 1
fi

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
