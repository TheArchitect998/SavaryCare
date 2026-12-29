# ADR 0002: OIDC-Anmeldung mit Pocket ID fuer die Entwicklung

Status: Entwurf; Schritt 1 freigegeben, Schritte 2 und 3 umgesetzt

## Kontext

Savary Verwaltung und Savary Pflegedoku erhalten eine gemeinsame, aber
anwendungsspezifisch geschuetzte Anmeldung. Die Gesamtplanung sieht einen
serverseitigen Backend-for-Frontend-Ansatz mit OIDC Authorization Code und
PKCE vor. Browser erhalten keine langlebigen Zugangstokens.

Der produktive Identitaetsdienst ist noch nicht entschieden. Keycloak und
Authentik sind weiter Kandidaten. Fuer die Entwicklung wird Pocket ID als
separate Testinstanz benoetigt. Pocket ID wird nicht als Entscheidung fuer den
Produktivbetrieb behandelt. Der Verwaltungs-Login und seine Callback-Routen
liegen unter der Verwaltungs-Web-Origin `http://localhost:5173`; der
Vite-Entwicklungsserver leitet `/auth` intern an das Verwaltungs-Backend
weiter. Das Backend bekommt keinen eigenen Host-Port.

Gemeinsame Arbeitsplaetze sind noch offen. Die hier genannten Sitzungszeiten
sind Entwicklungsstandardwerte und keine Festlegung fuer den Produktivbetrieb.
Insbesondere Passkey-Bindung, Benutzerwechsel, produktive Sitzungsdauer,
Geraetesperre und MFA fuer Pflegegeraete werden erst nach einem gesonderten
Sicherheitskonzept entschieden.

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
- Pocket ID erhaelt intern `http://pocket-id:1411` als `INTERNAL_APP_URL`.
  Seine Discovery veroeffentlicht damit interne Server-Endpunkte fuer
  Token- und Schluesselabrufe, waehrend Autorisierungs- und Logout-URLs die
  browser-erreichbare `APP_URL` verwenden. HTTP wird nur fuer die
  Entwicklungsumgebung zugelassen.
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
- Die Verwaltung verwendet den PostgreSQL-Server der Anwendung als
  Sitzungs-Speicher. Ein `ITicketStore` speichert die geschuetzten
  Authentifizierungstickets in der eigenen Tabelle
  `auth_session_tickets` der Verwaltungsdatenbank.
- Das Authentifizierungs-Cookie `Savary.Verwaltung.Session` enthaelt nur einen
  zufaelligen, undurchsichtigen Sitzungsschluessel. Identitaetsdaten und
  OIDC-Tokens verbleiben im serverseitigen, mit ASP.NET-Core-Data-Protection
  geschuetzten Ticket.
  Der Sitzungs-Speicher traegt keine Patienten- oder Fachdaten.
- PostgreSQL wird gewaehlt, damit Sitzungsdaten eine Fachabgrenzung zur
  Pflegedoku-Datenbank behalten und bei einem Neustart des Verwaltungs-Backends
  erhalten bleiben koennen. Der Browser ist dabei weiterhin von einer gueltigen
  serverseitigen Sitzung abhaengig. Ein Neustart des PostgreSQL-Containers kann
  Sitzungen erhalten, wenn das Datenvolumen erhalten bleibt; das Loeschen des
  Datenvolumens macht diese Sitzungen ungueltig.
- Die Leerlaufzeit betraegt standardmaessig 15 Minuten und wird bei Aktivitaet
  verlaengert. Die absolute Hoechstdauer betraegt standardmaessig 8 Stunden ab
  `auth_time` und wird durch Aktivitaet nicht verlaengert. Beide Werte sind in
  Minuten ueber `VERWALTUNG_SESSION_IDLE_MINUTES` und
  `VERWALTUNG_SESSION_MAXIMUM_MINUTES` konfigurierbar; die Hoechstdauer muss
  mindestens so lang wie die Leerlaufzeit sein.
- Jede neue Anmeldung fordert mit OIDC `prompt=login` und `max_age=0` eine
  erneute Anmeldung an. Das Backend prueft den `auth_time`-Claim gegen den
  Anmeldebeginn; fehlender oder veralteter `auth_time` wird abgelehnt. Eine
  abgelaufene Verwaltungs-Sitzung startet keine automatische Anmeldung.
- `GET /auth/session` meldet den Sitzungsstatus, verlaengert aber nicht die
  Leerlaufzeit. Die Verwaltungsoberflaeche fragt den Status im offenen Tab
  regelmaessig sowie nach Rueckkehr in den Tab oder aus dem Browser-Cache ab.
- Antworten unter `/auth` setzen `Cache-Control: no-store`; die Oberflaeche
  behandelt eine `401` von `/auth/session` als nicht angemeldet.
- Ist der PostgreSQL-Sitzungsspeicher nicht verfuegbar, wird eine Anmeldung
  beim Callback mit dem festen Fehlercode `callback` beendet, ohne ein
  Sitzungscookie auszustellen. `/auth/session` antwortet mit `503`; bei einem
  fehlgeschlagenen Logout wird das Browser-Sitzungscookie geloescht und mit
  dem festen Code `session-unavailable` zur Oberflaeche umgeleitet. Protokolle
  enthalten nur Operation und Ausnahmetyp, nicht die Ausnahme- oder
  Verbindungsdetails.
- Pocket ID v3.0.0 verarbeitet `max_age` und liefert `auth_time`. Die
  Nichtkonformitaet wurde in [Pocket-ID-Issue #1514](https://github.com/pocket-id/pocket-id/issues/1514)
  erfasst und mit [Pull Request #1520](https://github.com/pocket-id/pocket-id/pull/1520)
  behoben. Der Verwaltungs-Client muss zusaetzlich die Pocket-ID-Option
  **Require re-authentication** aktiviert haben.
- Abmeldung loescht zuerst die lokale Verwaltungs-Sitzung und leitet danach
  ueber den standardisierten OIDC-`end_session_endpoint` zur Anbieterabmeldung.
  Das Logout-Ziel nach der Anbieterabmeldung ist
  `http://localhost:5173/auth/signout-callback-oidc`.
- Der Sitzungs-Speicher ist kein Ersatz fuer Berechtigungspruefung. Rollen,
  Stationen und Patientenzuweisungen liegen weiterhin in der Savary Verwaltung.
- Der Produktivbetrieb ist keine ueber diese ADR bereits entschiedene
  Bereitstellungsentscheidung. Der PostgreSQL-Sitzungs-Speicher muss vor einem
  Pilot mit Echtdaten auf Sperrung, Ausfall und Wiederherstellung geprueft
  werden.

### CSRF und Abmeldung

- Alle zustandsaendernden Anmeldungsrueckwege und insbesondere Abmeldung
  werden abgesichert. Der OIDC-Callback nutzt State-/Korrelations- und
  Nonce-Pruefung; Abmeldung wird zusaetzlich mit Anti-Forgery-Schutz
  abgesichert.
- Ein Anti-Forgery-Token wird ueber `GET /auth/antiforgery-token` bereitgestellt
  und beim Logout im Formularfeld `__RequestVerificationToken` uebermittelt.
- Abmeldung erfolgt nur ueber `POST /auth/logout` und einen gueltigen
  Anti-Forgery-Token. Die Oberflaeche sendet diesen als natives Formular, damit
  der Browser der Weiterleitung zur Anbieterabmeldung folgen kann.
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

- Der zweite Schritt implementiert nur Anmeldung und Abmeldung in der
  Verwaltung. Rollen, Fachfunktionen und eine Oberflaeche sind nicht enthalten.
- Das Grundgeruest startet weiterhin ohne Fachfunktionen.
- Die Callback-URL fuer den Pocket-ID-Client lautet
  `http://localhost:5173/auth/signin-oidc`; die Logout-Callback-URL lautet
  `http://localhost:5173/auth/signout-callback-oidc`. Beide Pfade werden vom
  Verwaltungs-Web-Proxy an das Backend weitergeleitet.
- Callback-Fehler leiten mit dem festen lokalen Fehlercode `callback` zur
  Verwaltungsoberflaeche zurueck. Nicht verfuegbare OIDC-Discovery oder
  fehlende Provider-Endpunkte verwenden den festen Code
  `provider-unavailable`. Provider-Fehlertexte werden nicht in die URL
  uebernommen.
- Schritt 3 ergaenzt die Verwaltungs-Anmeldeoberflaeche mit Sitzungsstatus,
  Anmelden und Abmelden. Die Oberflaeche enthaelt weiterhin keine Rollen oder
  Fachfunktionen.
- Die Pocket-ID-Client-ID und das Client-Secret werden lokal in `.env`
  hinterlegt. Das Secret wird nicht eingecheckt. Die Compose-Umgebung
  veroeffentlicht den Verwaltungs-Backend-Port nicht.
- Die lokale Pocket-ID-Datenbank, deren Verschluesselungsschluessel und der
  Data-Protection-Schluesselring werden separat persistent gespeichert.
- Docker-Volume-Loeschungen machen Anmeldungen beziehungsweise Sitzungen
  ungueltig.
- Die HTTP-Ausnahme gilt nur fuer lokale Compose-Verbindungen zum
  Pocket-ID-Issuer und zum Verwaltungs-Backend. Produktivbetrieb und VPN
  brauchen TLS und freigegebene OIDC-Adressen.
- Ein isoliertes Compose-Projekt `savary-passkey-e2e` richtet den
  Pocket-ID-Client und einen synthetischen Benutzer pro Lauf ueber die
  dokumentierte Pocket-ID-API ein. Der `STATIC_API_KEY` wird nur zur Laufzeit
  erzeugt und an dieses Testprojekt uebergeben; er wird weder in `.env`
  geschrieben noch in das regulaere Entwicklungsprojekt eingebunden.
- Der E2E-Testclient muss `requiresReauthentication` aktiviert haben. Der
  Test liest diese Einstellung nach dem Anlegen erneut ueber die API aus und
  bricht ab, wenn Pocket ID sie nicht bestaetigt.
- Ein Chromium-Browsertest verwendet den virtuellen Playwright-Authenticator
  fuer Passkey-Registrierung, Anmeldung, Abmeldung und erneute Passkey-Abfrage.
  Ein Negativfall startet ohne registrierten Passkey und prueft, dass keine
  Verwaltungs-Sitzung entsteht.
- Das E2E-Projekt verwendet eigene Compose-Volumes und die Loopback-Ports
  21411, 25173, 25174 und 28082. Ein belegter Port fuehrt vor dem Start zu
  einem Fehler; das Aufraeumen nennt ausschliesslich das E2E-Projekt und
  entfernt keine Entwicklungs-Volumes.
- Playwright ist mit einer festen Version gepinnt. Traces, Videos,
  Screenshots und Testberichte werden nicht als CI-Artefakte hochgeladen.

## Pruefplan

- Pocket-ID-Container startet auf amd64 und arm64.
- Der gepinnte Image-Tag bleibt unveraendert.
- `APP_URL` ist `http://localhost:1411`.
- `INTERNAL_APP_URL` ist `http://pocket-id:1411`.
- Die OIDC-Discovery meldet denselben verifizierten Issuer.
- Pocket-ID-Verschluesselungsschluessel und Datenvolumen werden persistiert.
- Health-, Frontend- und Datenbanktests bestehen weiterhin.
- OIDC-Flow-Tests pruefen Authorization Code mit PKCE, State, Nonce,
  Issuer, `auth_time`, Abbruch, Sitzungsablauf, Anti-Forgery-Logout und
  Weiterleitung an den Provider-Endpunkt.
- Die Compose-Pruefung kontrolliert Sitzungs-, Callback- und Anti-Forgery-
  Endpunkte ueber die Verwaltungs-Web-Origin und dass der Verwaltungs-
  Backend-Port nicht veroeffentlicht ist. OIDC-Redirect-Parameter pruefen
  die .NET-Tests mit einem synthetischen Provider.
- Der E2E-Browsertest provisioniert Client und Benutzer ueber die
  dokumentierte Pocket-ID-API mit Laufzeit-Secrets und prueft
  `requiresReauthentication` explizit.
- Der virtuelle Authenticator prueft in Chromium auf amd64 und arm64
  Passkey-Registrierung, Anmeldung, Abmeldung und erneute Passkey-Abfrage.
- Ohne registrierten Passkey darf `/auth/session` keine Sitzung bestaetigen.
- CI laedt keine Traces, Videos, Screenshots oder Testberichte als Artefakte
  hoch.
