# ADR 0003: Verwaltungsbenutzer, Identitaetsaktivierung und Rollen

Status: Entwurf

## Kontext

Savary Verwaltung verwaltet lokale Benutzer, Rollen und App-Zugaenge. Die
Anmeldung erfolgt ueber einen OIDC-Identitaetsdienst. Der Produktivanbieter
bleibt offen. Pocket ID bleibt auf die Entwicklungsumgebung beschraenkt.

Die Personalabteilung legt Mitarbeitende vor der ersten Anmeldung an.
Eine erfolgreiche OIDC-Anmeldung allein erzeugt keinen Benutzerzugang.

Die geplante Erstanmeldung erfolgt voraussichtlich mit einem
FIDO2-Badge beziehungsweise einer FIDO2-Smartcard. Savary Care liest keine
Karte und verwendet keine Kartennummer als Identitaet. Türen, Drucker und
Zeiterfassung sind keine Bestandteile dieser Anwendung.

Zwei Betriebsformen sind moeglich:

- Stationsrechner mit persoenlichem Windows-Login und anschliessender
  Savary-Anmeldung
- gemeinsame Terminals und iPads mit direkter Anmeldung an Savary Care

Active-Directory-Anbindung, iPad-Anmeldung und Sitzungsdauer je Geraetetyp
bleiben offen. Auch Kartenausgabe, Verlustsperre, Ersatzweg,
Benutzerwechsel am gemeinsamen Terminal sowie Windows-/Linux-Tauglichkeit
bleiben gesondert zu entscheiden.

Der Ersatzweg fuer einen verlorenen Badge ist offen. Als Optionen werden
Ausgabe durch eine berechtigte Person oder ein Mailcode geprueft. Mailcode
allein ist kein 2FA-Ersatz und darf fuer Administratoren nicht verwendet
werden.

## Entscheidung

### Lokaler Benutzer

- Jeder Benutzer bekommt eine automatische, unveraenderliche interne
  Benutzer-ID.
- Eine Benutzer-ID wird niemals wiederverwendet.
- Eine Personalnummer ist optional und ersetzt nie die Benutzer-ID.
- Name und E-Mail-Adresse sind Personalfelder, keine Identitaetszuordnung.
- Position, Funktion und Beschaeftigungsstatus werden lokal verwaltet.

Die fuer den Verwaltungskern benoetigten Personalfelder sind:

- interne Benutzer-ID
- Vorname
- Nachname
- optional Personalnummer
- Position
- Funktion
- Beschaeftigungsstatus
- optional dienstliche E-Mail-Adresse
- Eintrittsdatum
- Austrittsdatum
- bestaetigte Rollen
- App-Zugaenge
- Ersteller und Zeitpunkte der relevanten Änderungen

Weitere Felder werden nur aufgenommen, wenn ein konkreter fachlicher Bedarf
nachgewiesen ist.

### OIDC-Identitaet

- Eine Benutzeridentitaet wird ausschließlich über Issuer und `sub`
  gebunden.
- Issuer und `sub` werden getrennt, unverändert und vollständig gespeichert.
- Die Kombination aus Issuer und `sub` ist eindeutig.
- E-Mail-Adresse, Anzeigename, Position, Funktion und Kartennummer werden nicht
  als Identitaet verwendet.
- Bei einer Aenderung oder Verfuegbarkeit eines Issuers wird keine automatische
  Zuordnung zu einer bestehenden Person vorgenommen.

### Anmeldung ohne Verknüpfung

Nach einer erfolgreichen OIDC-Anmeldung ohne gueltige Verknuepfung mit einem
lokalen Benutzer gilt:

- Es gibt keinen allgemeinen Anwendungszugriff.
- Die einzige erlaubte Aktion ist das Einloesen eines gueltigen,
  einmaligen Aktivierungscodes.
- Das Einloesen des Codes erfolgt ueber einen ändernden Endpunkt und benötigt
  CSRF-Schutz.
- Fehlversuche werden begrenzt.
- Abgelaufene oder bereits verwendete Codes werden abgelehnt.
- Ohne Code wird der geschützte Request mit `403` beendet.

Eine fehlende Anmeldung wird weiterhin mit `401` beantwortet. Ein bekannter,
nicht berechtigter oder gesperrter Benutzer wird mit `403` beantwortet.
Ist die Datenbank oder die Autorisierungsprüfung nicht verfügbar, wird
standardmäßig verweigert und mit `503` geantwortet.

Eine Warteliste unbekannter OIDC-Identitaeten wird nicht geführt.

### Aktivierungscode

- Personalverwaltung legt den Mitarbeiter an.
- Der Aktivierungscode ist einmalig und befristet.
- Der Klartextcode wird nicht gespeichert.
- Gespeichert wird nur ein Kryptohash des Codes.
- Fehlversuche werden begrenzt und protokolliert.
- Der Code wird nach erfolgreicher Einloesung ungültig.
- Die Verknuepfung mit Issuer und `sub` erfolgt erst bei erfolgreicher
  Aktivierung.
- Unbekannte E-Mail-Adressen oder Namen können keinen Aktivierungscode
  einloesen.

### CLI-Bootstrap

- Der lokale CLI-Bootstrap legt den ersten aktiven Systemadministrator an.
- Er darf nur ausgeführt werden, wenn kein aktiver Administrator existiert.
- Kein Standardzugang, Standardpasswort oder gemeinsamer Alltagslogin wird
  angelegt.
- Der Befehl gibt einen einmaligen Aktivierungscode aus.
- Der Befehl beendet den ersten Administrator nicht in einem automatisch
  freigeschalteten Login.
- Der Bootstrap wird protokolliert.
- Wiederholung nach vorhandener aktiver Administration wird abgelehnt.

### Wiederherstellung

- Wiederherstellung erfolgt ueber einen eigenen lokalen CLI-Befehl.
- Der Wiederherstellungsbefehl loest die vorhandene Verknuepfung des
  Zieladministrators zu Issuer und `sub`.
- Bestehende Sitzungen des Zieladministrators werden ungültig.
- Der Befehl gibt einen neuen einmaligen Aktivierungscode aus.
- Der alte Code und die alte Verknüpfung werden ungültig.
- Der Vorgang wird im Änderungsprotokoll erfasst.

### Neuverknüpfung

Eine Neuverknuepfung ist fuer verlorene Konten oder einen Produktivanbieter-
wechsel vorgesehen.

- Alte Verknuepfung und bestehende Sitzungen werden ungueltig.
- Issuer und `sub` werden neu gebunden.
- Der Vorgang erzeugt einen einmaligen, befristeten Aktivierungscode.
- Eine Neuverknuepfung benoetigt eine berechtigte Personalverwaltung oder
  Systemadministration entsprechend der umzusetzenden Betriebsrolle.
- Der Vorgang wird in derselben Transaktion protokolliert.

### Rollen und Rechte

- Personalverwaltung legt Mitarbeiter, Position und Funktion an.
- Personalverwaltung verwaltet Austritt und Positionswechsel.
- Systemadministration bestaetigt Rollen und App-Zugaenge.
- Personalverwaltung und Systemadministration sind getrennte Rollen.
- Niemand bestaetigt oder ändert die eigenen Rollen oder Rechte.
- Niemand bestaetigt den eigenen Aktivierungsstatus oder eigenen App-Zugang.
- Position und Funktion koennen einen konfigurierbaren Rollenvorschlag
  erzeugen.
- Der Vorschlag wird nicht automatisch wirksam.
- Eine andere berechtigte Person als die jeweilige betroffene Person muss den
  Vorschlag bestaetigen.

Im ersten Umsetzungsschritt wird nur die Rolle `Systemadministration`
geplant. Diese Rolle verwaltet den Verwaltungskern, erhält aber keinen Zugriff
auf Pflegedaten. Weitere Rollen bleiben offen.

App-Zugang und Rolle werden unabhängig geprüft:

1. gültige Anmeldung
2. aktiver Benutzer
3. Zugang zur jeweiligen App
4. erforderliche Rolle oder Einzelaktion

### Austritt und Positionswechsel

- Das Austrittsdatum wirkt bei jeder Berechtigungsprüfung.
- Ab dem Austrittsdatum werden alle Rollen und App-Zugaenge entzogen.
- Beim Positionswechsel werden bestehende Rechte nicht still übernommen.
- Alte Rechte werden entzogen oder gesperrt.
- Neue Rollen werden als Vorschlag erstellt und durch
  Systemadministration bestaetigt.
- Beim Austritt werden alle Sitzungen des Benutzers gelöscht.
- Beim Positionswechsel werden betroffene Sitzungen gelöscht, soweit Rechte
  entzogen oder geändert werden.

### Letzter Administrator

- Mindestens ein aktiver Administrator muss erhalten bleiben.
- Das Sperren, Entfernen oder Auslaufenlassen des letzten aktiven
  Systemadministrators wird vorab abgewiesen oder verhindert.
- Austritt und Austrittsdatum werden dabei wie Sperren behandelt.
- Die Prüfung erfolgt atomar mit der Änderung.
- Zwei aktive Administratoren werden empfohlen.

### CSRF und ändernde Endpunkte

Alle zustandsaendernden HTTP-Endpunkte benötigen CSRF-Schutz.

Das gilt insbesondere für:

- Aktivierung durch Einloesen eines Codes
- Benutzeraanlage
- Rollenbestaetigung
- App-Zugänge
- Sperren und Reaktivierung
- Austritt und Positionswechsel
- Neuverknuepfung

CLI-Befehle sind davon ausgenommen, weil sie nicht über HTTP ausgeführt
werden, benötigen aber eine eigene serielle Freigabe und vollständige
Protokollierung.

### Änderungsprotokoll

Ab der ersten Änderung wird jede Benutzer-, Rollen-, Zugangs- und
Identitätsänderung in derselben Datenbanktransaktion protokolliert.

Ein Eintrag enthält mindestens:

- technische UTC-Zeit
- handelnde Person oder CLI-Betriebskontext
- betroffene interne Benutzer-ID
- Aktion
- vorherigen und neuen Wert
- optionalen Grund
- Issuer und `sub`, soweit vorhanden
- Ergebnis

Erfasst werden unter anderem:

- Benutzeraanlage
- Aktivierung
- fehlgeschlagene Aktivierung
- Rollenbestaetigung
- App-Zugänge
- Sperre
- Austritt
- Positionswechsel
- Neuverknuepfung
- CLI-Bootstrap
- Wiederherstellung

Keine Kartennummern oder Gesundheitsdaten werden in technische Logs
geschrieben.

Das Protokoll ist nachvollziehbar, wird aber nicht als manipulationssicher
bezeichnet.

### Datenbankmigration und Rueckweg

- EF-Core-Migrationen werden für Schemaänderungen verwendet.
- Kleine additive Änderungen erhalten einen reversiblen Migrationspfad.
- Der primäre Rückweg ist ein vorab erstelltes Datenbankbackup mit
  anschließendem, getestetem Restore.
- Nicht vollständig reversible Datenänderungen erhalten keinen pauschalen
  EF-Down-Migrationsweg als Ersatz für ein Restore.
- Migration und Wiederherstellung werden mit synthetischen Daten getestet.

## Umsetzungsreihenfolge

1. ADR
2. Datenmodell mit Audit
3. Berechtigungsprüfung
4. CLI-Bootstrap und Aktivierung
5. Personalaufnahme und Rollen
6. Austritt, Sperre und Neuverknuepfung
7. Auditansicht und Restore-Test

Keine ändernde API wird ohne Berechtigungsprüfung und Auditierung umgesetzt.

## Alternativen

- E-Mail oder Name als Identitaet: verworfen.
- Kartennummer als Identitaet: verworfen.
- Erster Login gewinnt: verworfen.
- Standardpasswort oder gemeinsamer Alltagszugang: verworfen.
- Unbekannte Identitaeten in einer Warteliste: verworfen.
- OIDC-Provider-Rollen als alleinige Berechtigung: verworfen.
- Dauerhafte Berechtigungscaches: verworfen.
- Stationen, Patienten oder Pflegedaten in diesem Schritt: verworfen wegen
  begrenztem Umfang.

## Konsequenzen

- Personalverwaltung und Systemadministration müssen bereits technisch
  getrennt werden.
- Providerwechsel erfordert einen dokumentierten Neuverknuepfungsprozess.
- Kein Badge oder kein Kartenauslesegerät wird direkt von Savary Care
  gelesen.
- Ersatzwege und Gerätesitzungen bleiben zunächst offen.
- Erste Tests muessen Aktivierung, Sperre, Austrittsdatum,
  Administrator-Schutz und Datenbankausfall abdecken.

## Rechte-Check

| Operation | Prüfung | Fundstelle | Geplanter Test | Status |
|---|---|---|---|---|
| Geschützte Verwaltungsaktion | Anmeldung, aktiver Benutzer, App-Zugang, Rolle | Berechtigungsprüfung | 401, 403, gesperrt, Datenbankausfall | Entwurf |
| Aktivierungscode einlösen | Anmeldung vorhanden, gueltiger einmaliger Code, CSRF, begrenzte Versuche | Aktivierungsendpunkt | abgelaufen, wiederholt, anderer Benutzer | Entwurf |
| Mitarbeiter anlegen | Personalverwaltungsrolle, CSRF | Personalverwaltungsendpunkt | falsche Rolle, eigene Rechte | Entwurf |
| Rolle bestaetigen | Systemadministration, nicht eigener Benutzer, CSRF | Rollenendpunkt | eigene Rolle, fremde Rolle, fehlende Rolle | Entwurf |
| Austritt setzen | Personalverwaltungsrolle, Warnung oder Ablehnung des letzten Admins | Personalverwaltungsendpunkt | Austrittsdatum aktiv, letzter Admin | Entwurf |
| Benutzer sperren | berechtigte Rolle, nicht letzter Admin, CSRF | Sperrendpunkt | bestehende Sitzung, Parallelaufrufe | Entwurf |
| Neuverknuepfung | berechtigte Rolle, alte Verknüpfung, CSRF | Aktivierungs- und Identitaetslogik | veralteter Issuer, alte Sitzung, verlorenes Konto | Entwurf |
| Audit lesen | Systemadministration oder gesonderte Leseberechtigung | Auditansicht | falsche Rolle | Entwurf |

## Offene Entscheidungen

- Produktivanbieter: Keycloak oder Authentik
- Kartenausgabe, Sperre und Ersatz bei Verlust
- Ersatzweg und Berechtigung zur Ausgabe
- Mailcode-Ablauf und Missbrauchsschutz
- Active-Directory-Anbindung
- iPad-Anmeldung
- Sitzungsdauer je Gerätetyp
- Benutzerwechsel am gemeinsamen Terminal
- Windows- und Linux-Unterstützung des Anmeldewegs
- Tauglichkeit des Produktivanbieters fuer FIDO2-Badge oder Smartcard
- Konfiguration der Positions-Funktions-Rollenzuordnung
- Aufbewahrungsdauer von Aktivierungscodes und Auditdaten
