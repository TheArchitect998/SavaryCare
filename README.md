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

Dieses Repository enthält einen technischen Prototyp als Grundgerüst für die
lokale Entwicklung: zwei leere Weboberflächen, zwei APIs mit Health-Endpunkten
(technischen Zustandsprüfungen), getrennte PostgreSQL-Datenbanken und eine
separate Pocket-ID-Testinstanz fuer die spaetere OIDC-Anmeldung.
Anmeldung, Berechtigungen und Fachfunktionen sind **nicht** implementiert.
Nicht für Patientendaten, den Pilot- oder Produktivbetrieb verwenden.

## Lokal starten

Voraussetzungen: Docker mit Compose und Internetzugang zum erstmaligen
Herunterladen der Images und Abhängigkeiten. Die folgenden Befehle werden im
Repository-Verzeichnis ausgeführt.

1. `cp .env.example .env` ausführen und in `.env` drei unterschiedliche,
   zufällig gewählte lokale Datenbankpasswörter und einen zufällig gewählten
   Pocket-ID-Verschlüsselungsschlüssel setzen. Der Schlüssel muss mindestens
   16 Zeichen lang sein. Die Datei nicht weitergeben oder einchecken. Die
   Beispiele enthalten absichtlich keine Zugangsdaten.
2. `docker compose up --build` ausführen. Beim ersten Start werden die zwei
   Datenbanken und ihre Konten erstellt.
3. Im Browser öffnen:

   - Verwaltung: <http://localhost:5173>
   - Pflegedoku: <http://localhost:5174>
   - Pocket ID-Testinstanz: <http://localhost:1411>
      - Ersteinrichtung (Admin anlegen): <http://localhost:1411/signup/setup>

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
| `POCKET_ID_ENCRYPTION_KEY` | Verschlüsselungsschlüssel der separaten lokalen Pocket-ID-Testinstanz |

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
| Pocket ID | `http://localhost:1411/.well-known/openid-configuration` | Lokale OIDC-Discovery |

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

### Automatische Prüfungen

Der [CI-Workflow](.github/workflows/ci.yml) startet bei Pull Requests und
Pushes auf `main`. Er baut und testet beide Backends und Frontends auf
nativen GitHub-Runnern für `linux/amd64` und `linux/arm64`. Auf beiden
Architekturen baut er die vier Anwendungsimages, startet sie mit PostgreSQL
und führt die Compose-Integrationsprüfung aus. Die Datenbankpasswörter werden
für jeden Lauf zufällig erzeugt; Images werden nicht veröffentlicht.

Die Integrationsprüfung prüft Health-Endpunkte, die Erreichbarkeit der
Frontend-Startseiten der Vite-Entwicklungsserver und die Datenbanktrennung.
Die mit `npm run build` erzeugten statischen Bundles werden gebaut, aber
nicht ausgeliefert oder im Browser ausgeführt. Die Prüfung umfasst keine
Bedienbarkeit oder Barrierefreiheit, keine Authentifizierung oder fachlichen
Berechtigungen und keine Produktivbereitschaft. Das PostgreSQL-Image wird
bezogen, nicht selbst gebaut. Ob beide Runner-Läufe tatsächlich erfolgreich
waren, ist im jeweiligen GitHub-Actions-Lauf zu sehen.

## Lizenz

Dieses Repository steht unter der Apache License, Version 2.0. Siehe
[LICENSE](LICENSE). Die Lizenz gewährt keine Markenrechte am Namen
„Savary Care“ oder am Logo.
