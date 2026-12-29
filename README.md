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
separate Pocket-ID-Testinstanz. Das Verwaltungs-Backend bietet OIDC-Anmeldung,
serverseitige Sitzungen und Abmeldung; Rollen, Fachfunktionen und eine
Anmeldeoberfläche sind **nicht** implementiert. Nicht für Patientendaten, den
Pilot- oder Produktivbetrieb verwenden.

## Lokal starten

Voraussetzungen: Docker mit Compose und Internetzugang zum erstmaligen
Herunterladen der Images und Abhängigkeiten. Die folgenden Befehle werden im
Repository-Verzeichnis ausgeführt.

1. `cp .env.example .env` ausführen und die drei lokalen Datenbankpasswörter
   sowie einen zufällig gewählten Pocket-ID-Verschlüsselungsschlüssel setzen.
   Der Schlüssel muss mindestens 16 Zeichen lang sein. Die Datei nicht
   weitergeben oder einchecken.
2. `docker compose up -d pocket-id` ausführen. Pocket ID unter
   <http://localhost:1411/signup/setup> öffnen und das lokale Administratorkonto
   einrichten.
3. In Pocket ID unter **Administration → Clients → Add client** einen
   vertraulichen Client anlegen. Die lokale Konfiguration ist:

   - Name: `Savary Verwaltung`
   - Client-Typ: `Confidential`
   - Callback-URL: `http://localhost:5173/auth/signin-oidc`
   - Logout-Callback-URL: `http://localhost:5173/auth/signout-callback-oidc`
   - `Require re-authentication`: einschalten

   Client-ID und Client-Secret in `.env` als `VERWALTUNG_OIDC_CLIENT_ID` und
   `VERWALTUNG_OIDC_CLIENT_SECRET` eintragen. Pocket ID zeigt das Secret beim
   Anlegen einmalig an. Bei Verlust ein neues Secret erzeugen. Das Secret
   bleibt ausschließlich in `.env`; `.env.example` enthält nur leere Werte.
4. `docker compose up --build` ausführen. Beim ersten Start werden die zwei
   Datenbanken und ihre Konten erstellt.
5. Im Browser öffnen:

   - Verwaltung: <http://localhost:5173>
   - Pflegedoku: <http://localhost:5174>
   - Pocket ID-Testinstanz: <http://localhost:1411>

6. Mit `docker compose down` stoppen. Datenbank-, Pocket-ID- und
   Data-Protection-Volumes bleiben erhalten.
   Änderungen an den Passwörtern in `.env` ändern keine bereits initialisierten
   Datenbankkonten. Für eine neue lokale Testinstallation das zugehörige
   Compose-Volume nach Sicherung nicht mehr benötigter Daten gezielt entfernen;
   dadurch gehen alle enthaltenen Daten verloren. Eine fehlgeschlagene
   Erstinitialisierung muss vor einem erneuten Versuch bereinigt werden.

Alle veröffentlichten Ports sind nur an localhost gebunden. Der
Verwaltungs-Backend-Port und der Datenbankport sind nicht auf dem Host
veröffentlicht. Der Verwaltungs-Webserver leitet `/auth` und `/health` intern
an das Verwaltungs-Backend weiter. Der Stack ist eine Entwicklungsumgebung
ohne TLS oder Backup-Konzept.

Die Verwaltungsanmeldung fordert bei jeder neuen Anmeldung erneut eine
Passkey-Bestätigung an. Sitzungen enden nach 15 Minuten ohne Aktivität oder
absolut nach 8 Stunden, je nachdem, was zuerst eintritt. Aktivität verlängert
die absolute Höchstdauer nicht. Die Weboberfläche enthält noch keine
Anmeldebedienelemente; Login, Callback, Sitzungsstatus und Logout sind
Backend-Endpunkte.

### Konfiguration und Endpunkte

| Variable in `.env` | Zweck |
|---|---|
| `POSTGRES_PASSWORD` | Passwort des lokalen PostgreSQL-Administratorkontos |
| `VERWALTUNG_DB_PASSWORD` | Passwort des Datenbankkontos der Verwaltung |
| `PFLEGEDOKU_DB_PASSWORD` | Passwort des Datenbankkontos der Pflegedoku |
| `POCKET_ID_ENCRYPTION_KEY` | Verschlüsselungsschlüssel der separaten lokalen Pocket-ID-Testinstanz |
| `VERWALTUNG_OIDC_CLIENT_ID` | Client-ID des lokalen Pocket-ID-Clients |
| `VERWALTUNG_OIDC_CLIENT_SECRET` | Secret des lokalen Pocket-ID-Clients; geheim halten |
| `VERWALTUNG_SESSION_IDLE_MINUTES` | Inaktivitätsdauer der Verwaltungssitzung; Standard `15` |
| `VERWALTUNG_SESSION_MAXIMUM_MINUTES` | Absolute Höchstdauer ab Anmeldung; Standard `480` |

Compose übergibt den APIs zusätzlich `Database__Host`, `Database__Name`,
`Database__User` und `Database__Password`. Fehlende Werte verhindern den
Start. Die Verwaltungs-OIDC-Konfiguration wird erst benötigt, wenn ein
Anmelde- oder Abmelde-Endpunkt aufgerufen wird. Die Datenbanken `savary_verwaltung` und
`savary_pflegedoku` gehören jeweils dem gleichnamigen technischen Konto. Keine
Anwendung erhält Zugriff auf die Datenbank der anderen.

| Dienst | Endpunkt | Bedeutung |
|---|---|---|
| Verwaltung | `http://localhost:5173/health/live` | Prozess antwortet, über den Web-Proxy |
| Verwaltung | `http://localhost:5173/health/ready` | Eigene Datenbank erreichbar, über den Web-Proxy |
| Pflegedoku | `http://localhost:8082/health/live` | Prozess antwortet |
| Pflegedoku | `http://localhost:8082/health/ready` | Eigene Datenbank erreichbar |
| Pocket ID | `http://localhost:1411/.well-known/openid-configuration` | Lokale OIDC-Discovery |
| Verwaltung | `http://localhost:5173/auth/login` | Startet eine OIDC-Anmeldung |
| Verwaltung | `http://localhost:5173/auth/signin-oidc` | OIDC-Callback; im Browser automatisch aufgerufen |
| Verwaltung | `http://localhost:5173/auth/session` | Meldet den Sitzungsstatus ohne Identitätsdaten |
| Verwaltung | `http://localhost:5173/auth/antiforgery-token` | Liefert den Anti-Forgery-Token für Logout |
| Verwaltung | `POST http://localhost:5173/auth/logout` | Beendet die lokale Sitzung und startet die Provider-Abmeldung |

Health-Endpunkte sind ohne Anmeldung erreichbar und liefern keine fachlichen
Daten; `ready` antwortet bei Datenbankausfall mit HTTP 503. Für Logout muss
der Anti-Forgery-Token im Header `X-Savary-Antiforgery` mitgesendet werden.
Eine erfolgreiche Prüfung bestätigt weder Sicherheit noch Produktivreife.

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
npx playwright install chromium
npm run test:passkey-e2e
```

Die .NET-Tests prüfen den OIDC-Login-, Sitzungs- und Logout-Ablauf mit einem
synthetischen Provider; sie benötigen keine laufende Datenbank. Die letzte
Prüfung benötigt den gestarteten Compose-Stack und `curl`. Sie prüft
Anmeldestatus, einen abgewiesenen OIDC-Callback und den Anti-Forgery-Endpunkt
über den Web-Proxy sowie Provider-Discovery und die gegenseitige
Datenbanktrennung. Eine echte Anmeldung ist ohne manuell angelegten
Pocket-ID-Client und Passkey nicht Teil der automatisierten Prüfung.
Die Auswahl und Grenzen des Grundgerüsts stehen in der
[Architekturentscheidung](docs/architecture/0001-grundgeruest.md).

Der Passkey-Browsertest verwendet Chromium mit einem virtuellen Authenticator
und eine eigene Compose-Projektkennung (`savary-passkey-e2e`) mit eigenen
Volumes. Er nutzt die dedizierten Loopback-Ports 21411, 25173, 25174 und
28082; sind diese belegt, bricht der Start vor Änderungen an Containern ab.
Beim Aufräumen werden ausschließlich Container und Volumes dieses
E2E-Projekts entfernt. API-Schlüssel, Client-Secret, Datenbankpasswörter und
Testdaten werden pro Lauf synthetisch erzeugt und nicht in Dateien abgelegt.
Der Test prüft auch den fehlenden Passkey und die am Pocket-ID-Client
aktivierte Re-Authentifizierung. Für die lokale Ausführung wird Docker Compose
ab Version 2.24 benötigt. CI installiert Chromium und führt den Test auf
amd64 und arm64 aus; Traces, Videos, Screenshots und Testberichte werden nicht
als Artefakte hochgeladen.

### Automatische Prüfungen

Der [CI-Workflow](.github/workflows/ci.yml) startet bei Pull Requests und
Pushes auf `main`. Er baut und testet beide Backends und Frontends auf
nativen GitHub-Runnern für `linux/amd64` und `linux/arm64`. Auf beiden
Architekturen baut er die vier Anwendungsimages, startet sie mit PostgreSQL
und führt die Compose-Integrationsprüfung aus. Die Datenbankpasswörter werden
für jeden Lauf zufällig erzeugt; Images werden nicht veröffentlicht.

Die Integrationsprüfung prüft Health-Endpunkte, die Erreichbarkeit der
Frontend-Startseiten, die Verwaltungs-Authentifizierungs-Proxy-Strecke und
die Datenbanktrennung. Der Verwaltungs-Backend-Port darf nicht auf dem Host
veröffentlicht sein.
Die mit `npm run build` erzeugten statischen Bundles werden gebaut, aber
nicht ausgeliefert. Der Passkey-Browsertest prüft nur den beschriebenen
synthetischen lokalen OIDC-Ablauf. Die Prüfungen umfassen keine allgemeine
Bedienbarkeit oder Barrierefreiheit, keine fachlichen Berechtigungen und keine
Produktivbereitschaft. Das PostgreSQL-Image wird
bezogen, nicht selbst gebaut. Ob beide Runner-Läufe tatsächlich erfolgreich
waren, ist im jeweiligen GitHub-Actions-Lauf zu sehen.

## Lizenz

Dieses Repository steht unter der Apache License, Version 2.0. Siehe
[LICENSE](LICENSE). Die Lizenz gewährt keine Markenrechte am Namen
„Savary Care“ oder am Logo.
