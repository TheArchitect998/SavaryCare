# Savary Care

Savary Care ist eine geplante Plattform für professionelle Pflege. Dieses
Repository ist der Ausgangspunkt für die Neuentwicklung; die bisherige
Savary-Pflegedokumentation dient als fachliche Referenz und wird nicht
unverändert übernommen.

## Projektunterlagen

- [Gesamtplanung](docs/planung-savary-care.md)
- [Priorisierte Entscheidungsvorlage](docs/entscheidungsvorlage-savary-care.md)
- [Copilot-Anweisungen](.github/copilot-instructions.md)

## Markenmaterial

Die Savary-Care-Logos und Web-Icons liegen unter
[`Logo/savary-care/`](Logo/savary-care/). Herkunft und Lizenzhinweise stehen
in [`Logo/savary-care/README.md`](Logo/savary-care/README.md).

## Entwicklungsstatus

Dieses Repository enthält ein technisches Grundgerüst für die lokale
Entwicklung: zwei leere Weboberflächen, zwei APIs mit Health-Endpunkten
(technischen Zustandsprüfungen) und getrennte PostgreSQL-Datenbanken.
Anmeldung, Berechtigungen und Fachfunktionen sind **nicht** implementiert.
Nicht für Patientendaten, den Pilot- oder Produktivbetrieb verwenden.

## Lokal starten

Voraussetzungen: Docker mit Compose und Internetzugang zum erstmaligen
Herunterladen der Images und Abhängigkeiten. Die folgenden Befehle werden im
Repository-Verzeichnis ausgeführt.

1. `cp .env.example .env` ausführen und in `.env` drei unterschiedliche,
   zufällig gewählte lokale Passwörter setzen. Die Datei nicht weitergeben
   oder einchecken. Die Beispiele enthalten absichtlich keine Zugangsdaten.
2. `docker compose up --build` ausführen. Beim ersten Start werden die zwei
   Datenbanken und ihre Konten erstellt.
3. Im Browser öffnen:

   - Verwaltung: <http://localhost:5173>
   - Pflegedoku: <http://localhost:5174>

4. Mit `docker compose down` stoppen. Das Datenbankvolume bleibt erhalten.
   Änderungen an den Passwörtern in `.env` ändern keine bereits initialisierten
   Datenbankkonten. Für eine neue lokale Testinstallation das zugehörige
   Compose-Volume nach Sicherung nicht mehr benötigter Daten gezielt entfernen;
   dadurch gehen alle enthaltenen Daten verloren. Eine fehlgeschlagene
   Erstinitialisierung muss vor einem erneuten Versuch bereinigt werden.

Alle veröffentlichten Ports sind nur an localhost gebunden. Die Datenbank
hat keinen veröffentlichten Host-Port. Der Stack ist eine
Entwicklungsumgebung ohne TLS, Anmeldung, Absicherung oder Backup-Konzept.

### Konfiguration und Endpunkte

| Variable in `.env` | Zweck |
|---|---|
| `POSTGRES_PASSWORD` | Passwort des lokalen PostgreSQL-Administratorkontos |
| `VERWALTUNG_DB_PASSWORD` | Passwort des Datenbankkontos der Verwaltung |
| `PFLEGEDOKU_DB_PASSWORD` | Passwort des Datenbankkontos der Pflegedoku |

Compose übergibt den APIs zusätzlich `Database__Host`, `Database__Name`,
`Database__User` und `Database__Password`. Fehlende Werte verhindern den
Start. Die Datenbanken `savary_verwaltung` und `savary_pflegedoku` gehören
jeweils dem gleichnamigen technischen Konto. Keine Anwendung erhält Zugriff
auf die Datenbank der anderen.

| Dienst | Endpunkt | Bedeutung |
|---|---|---|
| Verwaltung | `http://localhost:8081/health/live` | Prozess antwortet |
| Verwaltung | `http://localhost:8081/health/ready` | Eigene Datenbank erreichbar |
| Pflegedoku | `http://localhost:8082/health/live` | Prozess antwortet |
| Pflegedoku | `http://localhost:8082/health/ready` | Eigene Datenbank erreichbar |

Die Endpunkte sind ohne Anmeldung erreichbar und liefern keine fachlichen
Daten; `ready` antwortet bei Datenbankausfall mit HTTP 503. Eine erfolgreiche
Prüfung bestätigt weder Sicherheit noch Produktivreife.

Änderungen unter den beiden `src`-Verzeichnissen werden im laufenden
Frontend-Entwicklungsserver übernommen. Nach anderen Änderungen Images mit
`docker compose up --build` neu bauen.

## Build und Tests

Bei lokaler Installation von .NET SDK 10.0.405 und Node.js 26:

```sh
dotnet test tests/verwaltung/Verwaltung.Tests.csproj -p:RestoreLockedMode=true
dotnet test tests/pflegedoku/Pflegedoku.Tests.csproj -p:RestoreLockedMode=true
npm ci
npm run build
npm test
sh tests/integration/verify-compose.sh
```

Die .NET-Tests prüfen die Health-Endpunkte ohne laufende Datenbank; die
letzte Prüfung benötigt den gestarteten Compose-Stack und `curl`. Sie prüft
die Endpunkte und die gegenseitige Datenbanktrennung.
Die Auswahl und Grenzen des Grundgerüsts stehen in der
[Architekturentscheidung](docs/architecture/0001-grundgeruest.md).

## Lizenz

Dieses Repository steht unter der Apache License, Version 2.0. Siehe
[LICENSE](LICENSE). Marken- und Namensrechte werden durch die Lizenz nicht
automatisch übertragen.
