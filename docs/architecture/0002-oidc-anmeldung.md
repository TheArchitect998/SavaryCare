# ADR 0002: OIDC-Anmeldung mit Pocket ID fuer die Entwicklung

Status: Entwurf, fuer Schritt 1 freigegeben

## Kontext

Savary Verwaltung und Savary Pflegedoku erhalten eine gemeinsame, aber
anwendungsspezifisch geschuetzte Anmeldung. Die Gesamtplanung sieht einen
serverseitigen Backend-for-Frontend-Ansatz mit OIDC Authorization Code und
PKCE vor. Browser erhalten keine langlebigen Zugangstokens.

Der produktive Identitaetsdienst ist noch nicht entschieden. Keycloak und
Authentik sind weiter Kandidaten. Fuer die Entwicklung wird Pocket ID als
separate Testinstanz benoetigt. Pocket ID wird nicht als Entscheidung fuer den
Produktivbetrieb behandelt.

Gemeinsame Arbeitsplaetze sind noch offen. Insbesondere Passkey-Bindung,
Benutzerwechsel, Sitzungsdauer, Geratesperre und MFA fuer Pflegegeraete werden
erst nach einem gesonderten Sicherheitskonzept entschieden.

## Entscheidung

### Identitaetsdienst und Protocolle

- Pocket ID wird im Entwicklungs-Compose in einer eigenen Container- und
  Dateninstanz betrieben.
- Die in der Entwicklung gepinnte Image-Version ist `v3.0.0`.
- Pocket ID wird fuer die Entwicklung nur mit Passkeys betrieben:
  Anmeldung per Login-Codes und die zweite Anmeldung ueber ein anderes
  Geraet werden deaktiviert; Benutzerregistrierung wird deaktiviert.
- Die Pocket-ID-Oeffentlichkeitsadresse ist in der Entwicklungsumgebung
  `http://localhost:1411`. Diese Adresse ist der OIDC-Issuer.
- Backends verwenden intern `http://pocket-id:1411` als
  `INTERNAL_APP_URL`. HTTP wird nur fuer die Entwicklungsumgebung zugelassen.
- Issuer-Ermittlung ueber OIDC-Discovery wird aktiviert. Die Issuer-Pruefung
  wird nie abgeschaltet. Wenn der konfigurierte Issuer oder der in der
  Discovery-Dokumentation gemeldete Issuer nicht verifiziert werden kann,
  wird der Anmeldevorgang abgebrochen und ein Fehler gemeldet.
- Der Produktivanbieter bleibt offen. Die Anwendung bindet keine
  Pocket-ID-spezifische Rollen- oder Benutzeradministrations-API ein.
- Nur der standardisierte OIDC Authorization Code Flow mit PKCE wird
  verwendet.

### Browser-Sitzung

- Eine geschuetzte serverseitige Sitzung bleibt im ASP.NET-Core-Backend.
- Der Browser erhaelt ein HttpOnly-Sitzungscookie. JavaScript darf OIDC-Tokens
  weder lesen noch speichern.
- Der Cookie-Name ist je Anwendung eindeutig:
  `Savary.Verwaltung.Session` fuer Verwaltung und
  `Savary.Pflegedoku.Session` fuer Pflegedoku.
- Der erste Umsetzungs-Commit fuer Verwaltung verwendet den
  PostgreSQL-Server der Anwendung fuer den verteilten Sitzungs-Speicher.
  Dazu wird eine eigene Sitzungstabelle in der Verwaltungsdatenbank verwendet
  und ueber einen `IDistributedCache`-Adapter angebunden.
  Der Sitzungs-Speicher traegt keine Patienten- oder Fachdaten.
- PostgreSQL wird gewaehlt, damit Sitzungsdaten eine Fachabgrenzung zur
  Pflegedoku-Datenbank behalten und bei einem Neustart des Verwaltungs-Backends
  erhalten bleiben koennen. Der Browser ist dabei weiterhin von einer gueltigen
  serverseitigen Sitzung abhaengig. Ein Neustart des PostgreSQL-Containers kann
  Sitzungen erhalten, wenn das Datenvolumen erhalten bleibt; das Loeschen des
  Datenvolumens macht diese Sitzungen ungueltig.
- Die Sitzung wird nach Ablauf beziehungsweise nach expliziter Abmeldung
  serverseitig geloescht. Ein Ablauf des Identitaetsdienstes wird beim
  Login beziehungsweise bei der naechsten geprueften Serveraktion beruecksichtigt.
- Der Sitzungs-Speicher ist kein Ersatz fuer Berechtigungspruefung. Rollen,
  Stationen und Patientenzuweisungen liegen weiterhin in der Savary Verwaltung.
- Der Produktivbetrieb ist keine ueber diese ADR bereits entschiedene
  Bereitstellungsentscheidung. Der PostgreSQL-Sitzungs-Speicher muss vor einem
  Pilot mit Echtdaten auf Sperrung, Ausfall und Wiederherstellung geprueft
  werden.

### CSRF und Abmeldung

- Alle zustandsaendernden Anmeldungsrueckwege und insbesondere Abmeldung
  werden mit serverseitigem Anti-Forgery-Schutz abgesichert.
- Abmeldung erfolgt nur ueber `POST` und einen gueltigen Anti-Forgery-Token.
  Der lokale Sessioneintrag wird geloescht, bevor der OIDC-Anbieter die
  Browser-Abmeldung beenden kann.
- Der Browser erhaelt nach der Abmeldung kein neues authentifiziertes
  Sitzungs-Cookie.

### Data Protection

- Die ASP.NET-Core-Data-Protection-Schluessel werden in einem persistenten,
  anonymen Docker-Volume je Anwendung abgelegt:
  `/var/lib/savary/data-protection/verwaltung`.
- Der Verwaltung-Cookie bleibt bei einem Neustart des Verwaltungs-Backends
  gueltig, solange der Schluesselring erhalten bleibt und die serverseitige
  PostgreSQL-Sitzung weiterhin existiert.
- Werden Schluesselring oder PostgreSQL-Sitzungsdaten geloescht, werden
  bestehende Browser-Sitzungen ungueltig. Neue Anmeldungen sind erforderlich.
- Schluessel werden nicht eingecheckt und nicht in der Repository-Konfiguration
  gespeichert.
- Ein produktives Backup muss Schluessel und Sitzungsspeicher gemeinsam mit
  der Verwaltungsdatenbank und nach geltendem Sicherheitskonzept sichern.

## Alternativen

- **Provider-Rollen als Autorisierung:** verworfen. Rollen, App-Zugaenge,
  Stationen und Zuweisungen bleiben in der Savary Verwaltung.
- **Cookies mit OIDC-Tokens im Browser:** verworfen, weil Browser-Speicher
  langlebige Zugangsdaten exponiert und keine serverseitige Widerrufung bietet.
- **Nur In-Memory-Sitzungen:** verworfen fuer die Verwaltung, weil ein
  Backend-Neustart die Anmeldung unkontrolliert beenden wuerde und keine
  nachvollziehbare Sitzungskontrolle bietet.
- **Keycloak oder Authentik schon in der Entwicklung:** verworfen fuer diesen
  ersten kleinen Schritt. Sie bleiben Produktivkandidaten und werden spaeter
  gegen dieselben OIDC-Faellen getestet.
- **Passwort oder Login-Code als Ersatz:** verworfen fuer Pocket ID in der
  Entwicklungsumgebung.

## Konsequenzen

- Der erste Schritt beweist nur Anmeldung und Abmeldung in der Verwaltung.
- Das Grundgeruest startet weiterhin ohne Fachfunktionen.
- Die lokale Pocket-ID-Datenbank, deren Verschluesselungsschluessel und der
  Data-Protection-Schluesselring werden separat persistent gespeichert.
- Docker-Volume-Loeschungen machen Anmeldungen beziehungsweise Sitzungen
  ungueltig.
- Die HTTP-Ausnahme gilt nur fuer Pocket ID und den lokalen Compose-Betrieb.
  Produktivbetrieb und VPN brauchen TLS und eine freigegebene OIDC-Adressen.
- Der virtuelle Playwright-Authenticator wird fuer Passkey-Tests verwendet,
  sobald der Login umgesetzt wird. Dieser Schritt 1 enthält noch keinen
  Browser-Login oder eine solche Providerkonfiguration in der Anwendung.

## Pruefplan des ersten Pull Requests

- Pocket-ID-Container startet auf amd64 und arm64.
- Der gepinnte Image-Tag bleibt unveraendert.
- `APP_URL` ist `http://localhost:1411`.
- `INTERNAL_APP_URL` ist `http://pocket-id:1411`.
- Die OIDC-Discovery meldet denselben verifizierten Issuer.
- Pocket-ID-Verschluesselungsschluessel und Datenvolumen werden persistiert.
- Health-, Frontend- und Datenbanktests bestehen weiterhin.
- Noch nicht testbar: Playwright-Passkey-Anmeldung, Anti-Forgery-Logout,
  Provider-Abmeldung und Session-Widerruf, weil dazu erst die Anwendungsschicht
  im naechsten Schritt implementiert wird.
