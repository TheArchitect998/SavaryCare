![Savary Care Logo mit Schriftzug](../Logo/savary-care/png/logo-full-600.png)

# Gesamtplanung: Savary Care

Stand: 23.12.2026 · Status: Produktplanung, vor Umsetzung freizugeben

## 1. Ziel und Rahmen

**Savary Care** ist die Dachmarke für Website, Anmeldung, Dokumentation und
zunächst zwei fachlich getrennte Anwendungen:

1. **Savary Verwaltung** (`savary-verwaltung`): Benutzer, Rechte, Organisation,
   Patientenaufnahme, Zuweisungen und Dokumentenarchiv.
2. **Savary Pflegedoku** (`savary-pflegedoku`): die fachliche
   Pflegedokumentation auf Grundlage des heutigen Funktionsumfangs.

Weitere Anwendungen unter der Dachmarke sind möglich und werden gesondert
geplant, beispielsweise für **Dienstplanung** oder **Abrechnung**. Sie sind
nicht Bestandteil des aktuellen v1-Umfangs. Die Architektur soll ihre spätere
Anbindung über definierte Schnittstellen und eigene Anwendungsrechte
ermöglichen; konkrete Funktionen und Abhängigkeiten sind noch offen.

Beide Anwendungen werden gemeinsam auf einem selbst betriebenen Docker-Server
ausgeführt. Ein Benutzer kann für eine, beide oder keine der Anwendungen
freigeschaltet werden. Eine gemeinsame Anmeldung bedeutet **keine** gemeinsame
Berechtigung.

Ziel ist eine schnelle, verständliche Pflegedokumentation, damit mehr Zeit für
die betreuten Menschen bleibt. Das Projekt ist als privates Open-Source-Projekt
ohne Abo-Stufen geplant: Alle Funktionen sollen jeder Einrichtung zur Verfügung
stehen. Kosten für Server, Betrieb und einen möglichen TI-Anschluss bleiben
davon unberührt.

Die [priorisierte Entscheidungsvorlage](./entscheidungsvorlage-savary-care.md)
enthält Empfehlungen, offene Zuständigkeiten und eine vorläufige
Aufwandsschätzung. Keine der Empfehlungen gilt bereits als beschlossen.

### KI-gestützte Entwicklung

Vibe Coding mit Copilot steht bei diesem Projekt stark im Fokus. Copilot soll
einen erheblichen Teil von Entwürfen, Implementierung, Tests und Dokumentation
unterstützen und kann die Entwicklungszeit deutlich verkürzen. Wie groß der
Zeitgewinn tatsächlich ist, wird anhand abgeschlossener und geprüfter Aufgaben
gemessen; die bisherige Aufwandsspanne enthält keinen pauschal behaupteten
KI-Rabatt.

Die verantwortlichen Menschen prüfen und verstehen Änderungen und bleiben für
Architektur, Sicherheit, Tests, fachliche Richtigkeit und Freigaben
verantwortlich. Generierter Code ist nicht ungeprüft produktionsreif. Keine
Patientendaten, Zugangsdaten oder andere vertrauliche Informationen an
KI-Dienste übermitteln; nur freigegebene, synthetische Beispiele verwenden.
Lizenz- und Datenschutzbedingungen der eingesetzten Werkzeuge vorab prüfen.

### Vereinbarte Rahmenbedingungen

- Deutschland; professionelle Pflegeheime und ambulante Pflegedienste.
- Zunächst eine Einrichtung je Installation, darin mehrere Stationen bzw.
  ambulante Organisationseinheiten. Eine spätere Erweiterung auf mehrere
  Einrichtungen soll möglich bleiben, wird aber nicht als fertige
  Mandantenfähigkeit behauptet.
- Zugriff zunächst im lokalen Netz bzw. für mobile Mitarbeitende über VPN.
  Kein direktes Freigeben der Anwendung ins Internet als Standard.
- Weboberfläche bleibt zentral. Windows- und Linux-Apps sind serverabhängige
  Clients, keine eigenständigen Server.
- Tablet-Nutzung ist wichtig; Windows oder Android sind noch nicht entschieden.
  iOS und macOS sind vorerst nicht im Umfang.
- Offline-Betrieb kommt erst später. Version 1 benötigt eine Serververbindung.
- Eine vollständige Neuinstallation ist gewünscht; die vorhandenen Testdaten
  müssen nicht zwingend übernommen werden. Vorhandene Funktionen sind fachlich
  zu prüfen, nicht ungeprüft zu verwerfen.
- Designskizzen für Stationsübersicht und Patientenansicht liegen vor; das
  visuelle Konzept bleibt bis zum Test mit Pflegekräften vorläufig.

### Ausgangslage

Der bisherige Prototyp (nicht Teil dieses Repositorys) ist eine Flask-Anwendung
mit SQLite, serverseitigen Templates, einem großen Anwendungsmodul und
Docker-Bereitstellung für amd64 und arm64. Er enthält bereits u. a.
Pflegeeinträge, Medikamente, Vitalwerte, Anordnungen, Wunden, Rollen,
Archivierung und Änderungshistorie. Die bisherige Dokumentation bezeichnet ihn
als Anwendung für ein vertrauenswürdiges Heimnetz; eine Freigabe für
professionellen Betrieb ergibt sich daraus nicht.

### Anforderungen aus der Praxis

Bei der Planung sollen lange Anmelde-, Öffnungs- und Speicherzeiten,
unübersichtliche Oberflächen, viele Klicks, ältere Hardware und fehlende
Schulungsmöglichkeiten berücksichtigt werden. Ein weiterer Ausgangspunkt ist
der als aufwendig geschilderte Ablauf bei einem Sturz mit Wunde: Bericht,
Sturzprotokoll und Wunde werden getrennt erfasst und anschließend gegebenenfalls
ausgedruckt und an den Arzt gefaxt. Die genannten 20–30 Minuten sind ein
Praxisbeispiel, keine bereits verifizierte Messung.

## 2. Abgrenzung und Verantwortlichkeiten

| Bereich | Savary Verwaltung | Savary Pflegedoku |
|---|---|---|
| Benutzer | Anlegen, sperren, verwalten; Identitätsdienst anbinden | Benutzerkennung und notwendige Anzeigenamen verwenden |
| Berechtigungen | App-Zugänge, Rollen, Stationen und Patientenzuweisungen vergeben | Bei jedem Zugriff fachliche Berechtigungen durchsetzen |
| Organisation | Einrichtung, Stationen, ambulante Einheiten und Zuordnungen | Zugeordnete Organisation und Patienten verwenden |
| Patienten | Aufnahme, administrative Stammdaten, Zuordnung, Archivstatus | Pflegebezogene Daten und Verlauf |
| Dokumente | Gemeinsames administratives Dokumentenarchiv, Rechte und Aufbewahrung | Fachliche Dokumente und Berichte mit kontrollierter Ablage |
| Pflege | Keine zweite Pflegeakte | Pflegeanamnese, Ziele, Maßnahmen, Verlauf, Vitalwerte, Medikamente, Wunden usw. |
| Identität | Administration über Verwaltung; Anmeldung über Identitätsdienst | Anmeldung über denselben Identitätsdienst |

Die endgültige Zuordnung einzelner Dokumentarten und Stammdaten wird mit
Pflegefachpersonen und Verwaltung abgestimmt. Eine Information hat jeweils
genau einen fachlichen Eigentümer. Keine Anwendung schreibt direkt in die
Datenbank der anderen.

## 3. Empfohlener Technologie-Stack

| Baustein | Empfehlung | Begründung und Einschränkung |
|---|---|---|
| Backend beider Anwendungen | C# mit ASP.NET Core auf einer zum Umsetzungszeitpunkt unterstützten .NET-LTS-Version | Typisierung, asynchrone APIs, gute Werkzeuge, Linux-Container auf amd64/arm64; fachlich getrennte Anwendungen statt vieler Kleinstservices |
| Weboberfläche | TypeScript, React, Vite, React Router | Gemeinsame, typisierte Komponenten und responsive Weboberfläche; Oberflächencode kann für Clients wiederverwendet werden |
| Datenbank | PostgreSQL, ein Server mit getrennten Datenbanken und jeweils eigenem technischen Konto | Transaktionen, parallele Zugriffe, stabile Migrationen und klare Eigentümerschaft; der einzelne Datenbankserver bleibt eine gemeinsame Ausfallstelle |
| Datenzugriff | Entity Framework Core und Npgsql | Migrationen und typisierter PostgreSQL-Zugriff; komplexe Abfragen bei Bedarf explizit optimieren |
| API-Vertrag | REST/JSON mit OpenAPI; generierter typisierter TypeScript-Client | Nachvollziehbare Verträge, Tests und weniger Abweichungen zwischen Backend und Oberfläche |
| Anmeldung | Keycloak als Ausgangskandidat; Authentik als Vergleich, jeweils mit OpenID Connect (OIDC) und OAuth 2.0 | Keine selbst entwickelte Anmeldung; Funktionsumfang, Lizenz und Betriebsaufwand vor Auswahl im Prototyp prüfen |
| Browser-Sitzung | Serverseitiger Backend-for-Frontend-Ansatz, OIDC Authorization Code mit PKCE | Browser erhält eine geschützte Sitzung statt langlebiger Zugangstokens im JavaScript-Speicher |
| UI-Bausteine | Eigenes Designsystem auf barrierearmen React-Primitives, z. B. Radix UI; Formulare mit React Hook Form und Zod | Einheitliche Interaktion und Validierung; Barrierefreiheit muss trotzdem geprüft werden |
| Tests | xUnit, ASP.NET-Core-Integrationstests, Testcontainers, Vitest/Testing Library, Playwright | Fachlogik, echte Datenbank, API-Rechte und wichtige Bedienabläufe abdecken |
| Desktop | Tauri 2 als zu validierende Option: Rust-Hülle und gemeinsame TypeScript-Oberfläche | Kleine serverabhängige Clients; OS-WebView, Plattform- und Store-Eignung zunächst per Prototyp prüfen |
| Reverse Proxy | Caddy oder Traefik, Entscheidung nach Betriebsprototyp; zunächst Caddy | Ein TLS-Einstiegspunkt, Routing und kontrollierte Sicherheitsheader |
| CI/CD | GitHub Actions, Docker Buildx, Image-Registry und Abhängigkeitsscans | Reproduzierbare Tests, Images und Releases für beide Serverarchitekturen |

Die Auswahl ist eine Empfehlung, keine Sicherheits- oder
Geschwindigkeitsgarantie. Entscheidend sind Architektur, sichere Konfiguration,
Tests und Messungen. Python/Flask könnte grundsätzlich ebenfalls sicher
betrieben werden; wegen Neuinstallation, langfristiger Strukturierung und
Typisierung wird hier ein gezielter Neuaufbau empfohlen. Bestehende
Berechnungen und Abläufe dienen als Referenz und benötigen Vergleichstests.
Rust wird nicht für das gesamte Backend vorausgesetzt.

Abhängigkeiten vor der Umsetzung auf Lizenz, Wartung, Sicherheitsstatus und
amd64-/arm64-Unterstützung prüfen; konkrete Versionen im Lockfile bzw. zentralen
Dependency-Management festschreiben. Keine unkontrollierten `latest`-Images.
Neue Infrastruktur wie Redis, Nachrichtensystem oder Objektspeicher erst bei
nachgewiesenem Bedarf hinzufügen.

### Identitätsdienst: Auswahl vor Umsetzung

Keycloak ist ein Ausgangskandidat, keine endgültige Festlegung. Authentik wird
als Alternative anhand derselben Kriterien untersucht: OIDC und PKCE,
Benutzerlebenszyklus über API, MFA und Sitzungsentzug, sichere Administration,
Backup und Wiederherstellung, Updates, Ressourcenverbrauch, Lizenzen und
Unterstützung für amd64/arm64. Beide Kandidaten zunächst mit synthetischen
Daten prototypisch prüfen; reale Betriebs- und Wartungszeiten auf der
Zielhardware messen. Authentik ist nicht automatisch einfacher oder
ressourcenschonender. Ergebnisse und Auswahl dokumentieren.

## 4. Architektur und Docker-Stack

```text
Browser / Desktop-App / Tablet-Browser
               |
        VPN bzw. lokales Netz
               |
       TLS-Reverse-Proxy
          /      |       \
  Verwaltung  Pflegedoku  Identitätsdienst
       |           |            |
       +-- interne APIs --------+
       |           |            |
       +------ PostgreSQL ------+
          getrennte Datenbanken
       + geschützter Dokumentenspeicher
```

Geplante Compose-Dienste:

| Dienst | Aufgabe |
|---|---|
| `savary-proxy` | Einziger regulär veröffentlichter Anwendungseinstieg |
| `savary-verwaltung` | Verwaltungsoberfläche, Verwaltungs-API und Patientenzuweisungen |
| `savary-pflegedoku` | Pflegeoberfläche und Pflege-API |
| `savary-identity` | Ausgewählter Identitätsdienst; Authentifizierung und Identitätsverwaltung |
| `savary-db` | PostgreSQL mit getrennten Datenbanken für Verwaltung, Pflegedoku und Identitätsdienst |

Die Namen sind Compose-Service-Namen; feste `container_name`-Angaben sind
nicht notwendig und würden parallele Installationen erschweren. Beide
Anwendungsdienste sind für den regulären Betrieb erforderlich. Die Datenbank
und internen APIs erhalten keine öffentlich veröffentlichten Ports. Separate
Dateivolumes für Dokumente sowie Datenbank- und Wiederherstellungskonzept
vorsehen. Ein Compose-Stack bietet für sich keine Hochverfügbarkeit;
Einzelserverausfall und Wiederanlauf sind ausdrücklich einzuplanen.

Ein gemeinsamer Hostname mit getrennten Pfaden ist eine mögliche
Bereitstellung; OIDC-Redirects, Proxy-Header, Cookie-Pfade, TLS und
Cross-Origin-Verhalten müssen im Prototyp konkret und sicher konfiguriert
werden. Auch im VPN HTTPS mit vertrauenswürdigem Zertifikat verwenden.
Interne Netzwerke sind kein Ersatz für Dienst- und Benutzerautorisierung.

Die Dateien werden zunächst auf einem persistenten, nur von zuständigen
Diensten erreichbaren Volume abgelegt; Metadaten und Berechtigungen liegen in
der Verwaltung. Keine direkt öffentlich erreichbaren Datei-URLs.
Datenbankänderung und Dateiablage erhalten ein erprobtes Verfahren für
unvollständige Uploads, Wiederholung und Bereinigung. Skalierung auf einen
S3-kompatiblen Speicher ist eine spätere Option, keine Voraussetzung für v1.

## 5. Identität, Rechte und Zusammenarbeit

### Anmeldung und Benutzerlebenszyklus

- Administratoren legen Benutzer ausschließlich über Savary Verwaltung an.
  Der Identitätsdienst verwaltet Zugangsdaten und Authentifizierung; die
  Verwaltung ist führend für fachliche Rollen und Zuweisungen.
- Benutzer bekommen über einen gemeinsamen Savary-Care-Einstieg Zugang zu
  genau den für sie freigegebenen Anwendungen. Ein Benutzer mit ausschließlich
  Pflegedoku-Rechten muss sich anmelden können, ohne Zugriff auf
  Verwaltungsfunktionen zu erhalten.
- Zwei getrennte App-Zugänge: `verwaltung.zugang` und `pflegedoku.zugang`.
  Darüber hinaus feingranulare Rechte für Aktionen und Daten. Rollen bündeln
  Rechte, ersetzen aber nicht die Prüfung der Patientenzuweisung. Weitere
  Anwendungen erhalten bei Bedarf eigene Zugangs- und Aktionsrechte;
  bestehende Freigaben gelten nicht automatisch für sie.
- Benutzer anlegen, ändern, sperren und reaktivieren benötigt einen
  nachvollziehbaren, wiederholbaren Abgleich mit dem Identitätsdienst. Die Verwaltung
  zeigt Teilfehler und den Synchronisationsstatus explizit an; keine
  Erfolgsmeldung bei fehlgeschlagenem Abgleich. Bei Ausfall keine neuen
  Berechtigungen vortäuschen.
- Für Ersteinrichtung und Notfallzugang ein dokumentiertes,
  besonders geschütztes Verfahren festlegen. Kein festes Standardpasswort
  und keine gemeinsame Alltagskennung.
- Für gemeinsam genutzte Stationsgeräte einen schnellen persönlichen
  Benutzerwechsel untersuchen, etwa mit Badge oder PIN. Identität und
  Berechtigungen müssen weiterhin eindeutig geprüft und Aktionen der richtigen
  Person zugeordnet werden. Sitzungswechsel, Gerätesperre, Verlust und
  Missbrauchsschutz sowie das Zusammenspiel mit MFA vor Umsetzung festlegen;
  ein Badge oder eine PIN allein wird nicht pauschal als ausreichend angenommen.

### Rechtekonzept

Ein Request wird serverseitig nur erlaubt, wenn **alle** Bedingungen erfüllt
sind: gültige Identität und Sitzung, aktives Benutzerkonto, Zugang zur
jeweiligen App, erforderliches Aktionsrecht sowie Berechtigung für die
betroffene Station und den konkreten Patienten. UI-Ausblendung allein ist
keine Berechtigungsprüfung.

Ausgangsrollen zur fachlichen Abstimmung: Systemadministration,
Einrichtungs-/Stationsleitung, Verwaltung, Pflegefachkraft und Pflegekraft.
Rollen und Rechte dürfen nicht allein aus Berufsbezeichnungen abgeleitet
werden. Technische Administration bedeutet nicht automatisch Einsicht in
Gesundheitsdaten. Notfallzugriff nur nach fachlicher Entscheidung, begründet,
befristet, gesondert berechtigt und besonders protokolliert.

Der maßgebliche Berechtigungsstand liegt in der Verwaltung. Pflegedoku fragt
ihn für geschützte Operationen über eine authentifizierte interne Schnittstelle
ab; beim Ausfall wird Zugriff auf geschützte Daten verweigert und eine klare
Fehlermeldung angezeigt. Für Version 1 keine länger gültigen lokalen
Berechtigungscaches vorsehen. Nach Entzug oder Sperrung muss der nächste
Autorisierungscheck den Zugriff verweigern; laufende Anfragen und bestehende
Sitzungen werden entsprechend behandelt. Sitzungen im Identitätsdienst zusätzlich
widerrufen. Änderungen, auch Patientenzuweisungen, auditieren.

### API-Schlüssel?

Ein gemeinsam gespeicherter API-Key allein beantwortet nicht, **welcher
Mensch** auf **welchen Patienten** zugreifen darf. Stattdessen: OIDC für
Personen und getrennte, möglichst kurzlebige Dienstidentitäten für
Server-zu-Server-Aufrufe, etwa OAuth-Client-Credentials. Dienstidentität,
Anwendungszweck und angeforderte Benutzeridentität sind serverseitig zu
prüfen; Nutzerangaben aus beliebigen Client-Headern werden nicht vertraut.
Dienstgeheimnisse getrennt verwalten und rotieren. Wenn dieser Mechanismus die
Prüfung der Benutzerdelegation nicht zuverlässig abbildet, einen geeigneten
standardkonformen Delegationsmechanismus vor Implementierung festlegen.

Die Verwaltung liefert nur notwendige Daten über versionierte interne APIs.
Dokumenten-Downloads und patientenbezogene Exporte müssen dieselben
Zugriffsprüfungen durchlaufen wie die Oberfläche. Integrationstests decken
alle Kombinationen aus App-Zugang, Aktion und Patientenzuweisung ab.

## 6. Datenmodell und Dokumentation

Grundobjekte: Einrichtung, Organisationseinheit/Station, Benutzer,
Mitgliedschaft, Rolle, Einzelrecht, Patient, Patientenzuweisung, Dokument,
Pflegeeintrag, Maßnahme, Medikation und Auditereignis. Stabile IDs statt Namen
als Verknüpfungen verwenden. Eine Einrichtungs-ID kann früh im Modell
mitgeführt werden; echte Mehrmandantenfähigkeit erfordert später zusätzlich
vollständige Isolation, Administration, Tests und Betriebsentscheidungen.

- Fachliche Ereigniszeit mit Zeitzone/Offset getrennt von technischer
  Erfassungszeit in UTC speichern; Autor und relevante Version festhalten.
- Fachliche Korrekturen und nachträgliche Ergänzungen nachvollziehbar
  modellieren; Aufbewahrung und Löschung fachlich und rechtlich abstimmen.
  „Niemals löschen“ nicht pauschal als Rechtsanforderung annehmen.
- Vorhandene Pflegefunktionen anhand einer Funktionsmatrix prüfen, darunter
  Medikamenten- und Bestandsberechnung, Wundverlauf, Vitalwerte, ärztliche
  Anordnungen, Druckansichten, Archiv, Historie und Uploads.
- Keine Gesundheitsdaten in technische Logs, Fehlermeldungen, URLs,
  CI-Ausgaben oder Testberichte aufnehmen. Testdaten synthetisch erzeugen.
- Dokumentenarchiv mit Zugriffskontrolle, erlaubten Dateitypen, Größenlimit,
  sicherer Inhaltsprüfung, Download-Headern und Malware-Prüfstrategie.
  Was bei nicht verfügbarem Scanner geschieht, vor Freigabe entscheiden.
- Datenschema versionieren; Datenbankmigrationen vor dem Start kontrolliert
  ausführen und Restore-/Rollback-Verfahren testen.

### Fachliche Arbeitsabläufe: Vorschläge für v1

- **Anordnungen:** Offene Anordnungen auf der Startseite anzeigen und deren
  Durchführung nach Berechtigungsprüfung direkt dokumentieren. Sichtbar machen,
  ob gespeichert wird, gespeichert wurde oder ein Fehler aufgetreten ist.
- **Sturz und Wunde:** Ein Assistent soll Angaben einmal erfassen und daraus
  Berichtsentwurf, Sturzprotokoll, Wunddokumentation und Arztmitteilung zur
  fachlichen Prüfung vorbereiten. Keine automatische Übernahme oder Versendung
  ohne vorgesehene Prüfung und Freigabe; Verantwortlichkeit und Verknüpfungen
  der Einträge definieren.
- **Wunddokumentation:** Verständliche deutsche Textbausteine mit
  Fachbegriffen anbieten, ohne Befunde vorauszuwählen. Inhalt und Begriffe mit
  Pflegefachpersonen prüfen.
- **Arztkommunikation:** Für v1 ein kompaktes PDF zur Verwendung für Fax oder
  KIM prüfen; eine direkte KIM-Anbindung ist eine spätere Erweiterung. Die
  Einrichtung bestätigt vor Einsatz schriftlich ihren Prozess und die
  Zuständigkeit für Prüfung, Empfänger und sichere Übermittlung; technische
  oder vertragliche Mitverantwortung anderer Beteiligter ist gesondert zu
  klären.

Sturz-Assistent und Arztmitteilung vor einer Aufnahme in v1 separat auf
Zweckbestimmung und mögliche Medizinprodukte-Einordnung prüfen; eine
rechtliche Prüfung folgt der tatsächlichen Funktion, nicht ihrem Namen.
Umfang und Textbausteine sind optional und noch nicht Bestandteil eines
verbindlichen Meilensteins. Der konkrete v1-Umfang, Pflichtangaben und die
Abläufe werden fachlich abgenommen; die Vorschläge ersetzen keine ärztliche
Anordnung.

## 7. Sicherheit, Datenschutz und fachliche Freigabe

- Gesundheitsdaten sind besonders geschützt. Verantwortliche müssen
  Rechtsgrundlagen, TOM, Auftragsverarbeitung, Rollen, Aufbewahrung,
  Löschkonzept und die Erforderlichkeit einer Datenschutz-Folgenabschätzung
  mit Datenschutz- und Rechtsberatung klären. Die Planung ersetzt keine
  rechtliche Prüfung.
- Zweckbestimmung, Funktionsumfang und Herstellerpflichten einschließlich
  möglicher Medizinprodukte-Einordnung gesondert prüfen; keine pauschale
  Konformitätsbehauptung. Pflegeprozesse und Berechnungen fachlich abnehmen.
- MFA mindestens für privilegierte Konten vorsehen; Rollout und
  Wiederherstellung mit dem Betreiber festlegen. Sichere Cookies, CSRF-Schutz,
  Eingabevalidierung, Schutz vor Brute-Force und Sitzungsablauf umsetzen.
- Rollen und Datenzugriffe standardmäßig verweigern; Rechteänderungen,
  administrative Aktionen und relevante Zugriffe nachvollziehbar
  protokollieren. Zugriff auf Auditdaten beschränken und Schutz vor
  Manipulation sowie Aufbewahrungsdauer gemeinsam festlegen.
- Container nicht privilegiert und möglichst mit nicht-root-Benutzer
  betreiben; Linux-Rechte, minimierte Images, Netzwerksegmentierung, Ressourcen,
  Healthchecks und Updates dokumentieren. Geheimnisse nicht ins Repository,
  in Images oder clientseitigen Code schreiben.
- Verschlüsselung beim Transport und für Datenträger, Dokumente und Backups
  nach Betreiberkonzept; Schlüssel getrennt verwalten und
  Wiederherstellbarkeit erproben.
- Vor Produktivfreigabe Bedrohungsmodell, Berechtigungs- und
  Sicherheitsprüfung, Datenschutzprüfung, Backup-Restore und fachliche
  Abnahme durchführen. Der bestehende Hash-Verbund allein garantiert keine
  Manipulationssicherheit gegen privilegierten Systemzugriff.

## 8. Oberfläche und Clients

### Gemeinsames Design

Ein gemeinsames Savary-Care-Designsystem mit Logo, Farb- und
Typografietokens, Formularen, Tabellen, Dialogen, Statusanzeigen und
Navigation. Klare Kennzeichnung der aktiven Anwendung; gemeinsamer
Login-Screen mit anwendungsabhängigem Einstieg. Die Website und Dokumentation
erhalten dieselbe Dachmarke. Vorhandene Savary-Care-Logodateien können nach
Gestaltungsprüfung wiederverwendet werden.

Desktop-, Tablet- und Smartphone-Layouts; große Touch-Ziele, Tastaturbedienung,
sichtbarer Fokus, ausreichende Kontraste, Screenreader-Beschriftungen,
verständliche Fehler und keine alleinige Farbcodierung. WCAG 2.2 AA als
Prüfziel; rechtliche Anwendbarkeit gesondert klären. Pflege- und
Verwaltungsarbeitsabläufe mit realistischen, synthetischen Testfällen und
Fachpersonen überprüfen. Die vorliegenden Skizzen vor verbindlicher Festlegung
in einen klickbaren Prototyp überführen und mit Pflegekräften testen.

#### Gestaltung und Bedienung

- Eigenständige, übersichtliche und flüssige Oberfläche, auch auf älterer
  Hardware; kein generischer Standardlook oder aufwendige Glaseffekte.
  Übergänge kurz und dezent, ohne Unschärfeeffekte.
- Häufig benötigte Aufgaben auf der Startseite mit wenigen Schritten erreichbar.
  Einklappbare Seitenleiste, Suche nach Patienten und Funktionen sowie ein
  Visitenmodus sind vorgesehen.
- Patientenkopf mit Name, Geburtsdatum und Allergien an gleichbleibender
  Position in der Patientenansicht; Sichtbarkeit und Vertraulichkeit auf
  gemeinsam genutzten Geräten prüfen.
- Helles und dunkles Thema sowie zwei bis drei farbige Varianten auf Basis der
  Petrol- und Blautöne des Logos. Warnfarben bleiben themenübergreifend
  konsistent; Warnungen zusätzlich durch Text oder Symbol kennzeichnen.
- Register per Ziehen **und** Tastatur/Pfeiltasten verschieben. Startseiten-
  Bausteine ein- und ausblenden und sortieren; Rollenvorlagen und Zurücksetzen
  anbieten. Persönliche Einstellungen am Benutzerkonto speichern.
- Stationsübersicht mit Kacheln für offene Anordnungen, fällige Medikamente und
  neue Ereignisse; Patientenansicht mit festem Kopf, verschiebbaren Registern
  und sichtbarem Speicherstatus. Die vorliegenden Beispiele verwenden erfundene
  Daten und sind Gestaltungsentwürfe, keine fachlich freigegebenen Abläufe.

### Schulung und Hilfe

Rollenbezogene Handbücher für Administration, Pflegefachkräfte und Pflegehelfer,
markierte Bilder, kurze Videos, kontextbezogene Hilfe und druckbare Aushänge
vorsehen. Ein Übungsmodus verwendet ausschließlich erfundene Daten in einer
technisch getrennten Umgebung mit eigener Datenbank, getrennten Zugangsdaten,
Speichern und Berechtigungen; kein Zugriff auf Produktivdaten und keine Kopie
echter Patientendaten. Die Umgebung ist eindeutig gekennzeichnet.
Trennung und fehlenden Zugriff durch Tests prüfen. Umfang und Bereitstellung
vor dem Pilotbetrieb festlegen.

### Windows und Linux

Die Webanwendung ist der erste vollständige Client. Für Windows und Linux
anschließend Tauri-Prototyp mit derselben Oberfläche, Serverauswahl und
sicherer Anmeldung entwickeln. Der Client enthält keine vollständige
eigenständige Serverlogik und speichert keine Patientendaten für Offline-Arbeit.
Keine fest einprogrammierten Dienstgeheimnisse.

Desktop-Anmeldung als öffentlicher OAuth-Client mit Systembrowser,
Authorization Code und PKCE konzipieren; Redirect, Tokenspeicher,
Abmeldung und Zertifikatsprüfung plattformgerecht prüfen. Keine dauerhaften
Tokens in `localStorage`; Betriebssystem-Schlüsselspeicher und
Sitzungslebensdauer im Prototyp evaluieren. Keine beliebigen externen Seiten
mit privilegierten nativen Schnittstellen laden. Der Desktop-Flow ist
gegenüber dem Browser-BFF separat zu testen.

Windows: Microsoft-Store-Veröffentlichung prüfen, einschließlich
Partner-Center-Konto, Zertifizierung, Paketierung und Updates; alternativ
verwalteter Installer. Linux hat keinen einheitlichen Store: zunächst
Flatpak/Flathub als Ziel prüfen und alternative Paketierung festlegen.
Store-Regeln, Kosten, Zertifikate, Freigabe- und Updatewege vor Veröffentlichung
aktuell verifizieren. Tauri nutzt Windows-WebView2 bzw. WebKitGTK unter Linux;
Verfügbarkeit und unterstützte Distributionen müssen getestet werden.

Android ist nach Geräteentscheidung gesondert zu bewerten: zunächst
Tablet-Browser über VPN, später gegebenenfalls Android-App und deren
Verteilung. Keine Zusage für Android-Store oder mobile native Funktionen
ohne gesonderten Prototyp.

### Offline: spätere Ausbaustufe, nicht v1

Version 1 darf keine Offline-Verfügbarkeit der Anwendung suggerieren.
Ein separat freigegebenes Notfall-PDF nach Abschnitt 9 wäre eine bewusst
angelegte, geschützte Datenkopie und keine Offline-Funktion der Anwendung.
Für später sind vor Umsetzung gesondert festzulegen: welche Daten und
Aktionen offline erlaubt sind, geschützte lokale Speicherung und
Geräteverwaltung, Offline-Anmeldung und maximale Gültigkeit, Geräteverlust,
Rechteentzug, Datenminimierung, Konfliktlösung, idempotente Synchronisation,
Auditierung, Zeitstempel und sichere Wiederherstellung. Ein Rechteentzug kann
ein nicht verbundenes Gerät nicht sofort erreichen. Konflikte bei Pflege- oder
Medikationsdaten dürfen nicht stillschweigend automatisch überschrieben
werden. Architektur und APIs sollen Erweiterungen ermöglichen, ohne eine
Offlinefähigkeit oder Synchronisationsstrategie vorzutäuschen.

## 9. Betrieb, Sicherung und Wiederherstellung

### Betreiber- und Unterstützungsmodell

Vor Meilenstein 0 ein tragfähiges Betriebsmodell als Vorschlag festlegen:
Wer installiert, überwacht und aktualisiert, Sicherungen prüft, Notfallhilfe
leistet und Sicherheitsmeldungen bearbeitet? Für einen Pilot müssen
Einrichtung und gegebenenfalls beteiligte Dienstleister diese Aufgaben und
Vertretungen schriftlich vereinbaren. Der Betrieb kann durch die Einrichtung
oder einen beauftragten Dienstleister erfolgen; die rechtliche Stellung als
datenschutzrechtlich Verantwortlicher oder Auftragsverarbeiter ergibt sich
aus den tatsächlichen Umständen und ist rechtlich zu prüfen. Open Source oder
Selbst-Hosting allein beantwortet diese Frage nicht.

Verfügbarkeit und Umfang von Support, Reaktionszeiten, Sicherheitsupdates,
Wartungsdauer, Finanzierung, Haftung, Eskalation sowie Ausstieg und Übergabe
schriftlich klären. Keine Support- oder Verfügbarkeitszusage aus dem
Open-Source-Status ableiten. Vor Echtdaten zusätzlich Verträge und gegebenenfalls
Auftragsverarbeitung, Meldewege, Wiederherstellung und Vertretung verbindlich
festlegen; ohne zuständigen Betrieb kein Produktivpilot.

- Multi-Arch-Images für `linux/amd64` und `linux/arm64` bauen und je
  Architektur tatsächlich starten und testen; nicht nur deklarieren.
  Ein Compose-Stack soll bei kompatiblen Hosts das passende Image auswählen.
- Externe Erreichbarkeit standardmäßig ausschließlich über VPN/LAN und
  dokumentierte Firewall-Regeln; VPN selbst ist Teil des
  Betreiberkonzepts, nicht automatisch durch Compose eingerichtet.
- Alle PostgreSQL-Datenbanken **und** Dokumentenvolumes konsistent sichern;
  getrennte, verschlüsselte und zugriffsgeschützte Backup-Kopien vorsehen.
  Konsistenz zwischen Datenbank und Dateien beim Backup ausdrücklich
  sicherstellen. Wiederherstellung auf einem sauberen System inklusive
  Identitätsdienst und Schlüsseln regelmäßig praktisch testen.
- Betriebshandbuch für Installation, Erstkonfiguration, TLS, Nutzeranlage,
  Updates, Überwachung, Wiederherstellung, Sicherheitsvorfälle und
  Außerbetriebnahme. Produktiv- und Testumgebung trennen.
- Verfügbarkeit, Speicherplatz, Backup-Erfolg und Dienstzustand überwachen,
  ohne Patientendaten in Metriken und Logs preiszugeben.
- Konkrete Wiederanlaufzeit (RTO), maximal tolerierter Datenverlust (RPO),
  Backup-Intervall, Log-Aufbewahrung und Alarmwege mit dem Betreiber
  festlegen; bis dahin keine Verfügbarkeitsgarantie behaupten.
- Releaseprozess mit signierten bzw. auf Integrität geprüften Artefakten,
  SBOM, Schwachstellenscan und dokumentiertem Patch-Verfahren. Updates zuerst
  in Testumgebung mit Backup und Wiederherstellungsplan erproben.

### Updates mit kurzer Unterbrechung

Als zu prüfendes Ziel gelten höchstens fünf Minuten Unterbrechung pro regulärem
Update, angestrebt zwei Minuten; bei Fehlschlag soll die Rückkehr zum alten
Stand innerhalb von 15 Minuten untersucht werden. Diese Werte sind keine
Garantie und hängen unter anderem von Hardware, Datenmenge, Migration und
Backup ab. Unterbrechung und Wiederherstellung im Prototyp messen; besonders
prüfen, ob ein Rücksetzen mit erfolgten Datenänderungen sicher möglich ist und
welcher Datenverlust dabei droht.

Images vorab laden und möglichst nur geänderte Dienste neu starten.
Datenbankschemata schrittweise und versionskompatibel ändern: zunächst
ergänzen, alte Strukturen erst in einem späteren Release entfernen. Vor jedem
Update Backup, Testlauf und einen getesteten Rückweg vorsehen. Größere
Datenübernahmen getrennt planen und ankündigen. Updates nicht während
Übergaben, Medikamentenrunden oder Visiten durchführen und in der Anwendung
ankündigen; genaue Wartungsfenster mit der Einrichtung festlegen.

### Notfalldokumentation bei Systemausfall

Als Vorschlag für v1, dessen Aufnahme sowohl eine dokumentierte
Datenschutzfreigabe als auch eine fachliche Freigabe voraussetzt: regelmäßig
ein Notfall-PDF je Station erzeugen, pro Patient eine
neue Seite, mit eindeutig sichtbarem Erstellungszeitpunkt. Vorgeschlagene
Inhalte sind Name, Geburtsdatum, Allergien, Diagnosen, Medikationsplan, offene
Anordnungen, Risiken, Patientenverfügung, Notfallkontakte und ein Blatt für
handschriftliche Nachdokumentation. Inhalt, Datenminimierung und tatsächliche
Verfügbarkeit je Datenart fachlich prüfen; für den Pilot zunächst einen
kleineren Datensatz ohne Patientenverfügung erwägen. Auch die reduzierte
Variante benötigt eine eigene Freigabe. Ohne beide Freigaben kein Notfall-PDF.
Ein separat abgestimmtes Ausfallverfahren ist unabhängig davon immer
erforderlich.

Eine geschützte Ablage auf einem Stationsrechner und Erinnerungen an
Stationsleitungen zur Aktualisierung und zum Ausdruck sind vorgesehen. Vor
Umsetzung Zugriff und Berechtigungen, Verschlüsselung, Schlüsselverwaltung,
Protokollierung von Erzeugung und Download, Aufbewahrung, Austausch und
Löschung sowie Maßnahmen bei Geräteverlust festlegen. Ausdrucke verschlossen
aufbewahren und veraltete Exemplare sicher vernichten. Ein Rechteentzug kann
bereits exportierte oder gedruckte Kopien nicht sofort unzugänglich machen.
Der Stand kann veraltet sein und ist ausdrücklich zu kennzeichnen; die
Einrichtung muss einen sicheren Ablauf für Aktualisierung und Umgang mit
veralteten Informationen festlegen.

Während des Ausfalls auf Papier dokumentierte Einträge nach Wiederanlauf mit
tatsächlicher Ereigniszeit nachtragen und als nachgetragen kennzeichnen.
Zuständigkeiten, Prüfung und Abgleich mit zwischenzeitlichen Änderungen vor
Freigabe festlegen. Das Notfallverfahren ersetzt weder Backup noch einen
vollwertigen Offline-Betrieb.

### Spätere Zusatzanwendung: Medikamente richten

Nach v1 ist eine eigene Anwendung auf einem fest am Medikamentenschrank
installierten Touchscreen vorgeschlagen. Sie erhält eigene Anwendungsrechte und
wird gesondert fachlich, sicherheitstechnisch und hinsichtlich einer möglichen
Medizinprodukte-Einordnung geprüft.

- Vorgesehener Ablauf: Eine zuständige Pflegefachkraft gibt Änderungen am
  Medikamentenplan frei; danach werden sie an den Schrank übertragen. Setzen,
  Prüfen und Verabreichung werden jeweils einer Person und Zeit zugeordnet;
  die Prüfrückmeldung geht an das Hauptsystem. Die Benutzerzuordnung ist keine
  qualifizierte elektronische Signatur.
- Anzeige je Patient mit Name, Geburtsdatum, gegebenenfalls Foto, Medikamenten
  und Dosierung sowie wer wann gesetzt und geprüft hat. Fotos und weitere
  Daten nur nach geklärter Rechtsgrundlage und Berechtigung verwenden.
- Nicht freigegebene Änderungen sofort sichtbar machen und das Abhaken für den
  betroffenen Patienten sperren. Änderungen alt und neu gegenüberstellen und
  den Prüfstatus betroffener Medikamente zurücksetzen. Ohne aktuelle
  Verbindung warnen und die Funktion sperren.
- Abgleich mit ärztlicher Anordnung und bei Hochrisikomedikamenten eine zweite
  Freigabe prüfen. Vor Umsetzung klären, ob Setzen und Prüfen durch
  unterschiedliche Personen erfolgen müssen, wie Ausnahmen im Nachtdienst
  dokumentiert werden und welche Regeln für Bedarfsmedikation, Pausen,
  Allergien und Betäubungsmittel gelten. Barcode-Scan bleibt eine spätere
  Option.

## 10. Projektstruktur und Abhängigkeiten

Vorschlag für ein gemeinsames Repository:

```text
apps/
  verwaltung/       # Verwaltungs-Backend und Weboberfläche
  pflegedoku/       # Pflege-Backend und Weboberfläche
  desktop/          # spätere Windows-/Linux-Client-Hülle
packages/
  ui/               # Designsystem
  api-client/       # generierte API-Typen und Clients
deploy/
  compose/          # Stack, Beispiele ohne echte Geheimnisse
docs/
  architecture/     # Entscheidungen, APIs, Rechte und Datenmodell
  operations/       # Installation, Backup, Restore, Updates
  user/             # Benutzerhandbuch
tests/
  e2e/              # anwendungsübergreifende Abläufe
```

Gemeinsame Pakete enthalten keine fachlichen Datenbankzugriffe und keine
versteckten Abhängigkeiten zwischen den Anwendungen. API-Versionen und
Kompatibilität werden in CI geprüft. Verzeichnisstruktur ist ein Vorschlag
und wird bei Projektinitialisierung konkretisiert.

## 11. Umsetzung in Meilensteinen

| Phase | Ergebnis und Abnahmekriterium |
|---|---|
| Vor 0. Entscheidungsphase | Vorläufiges Betreiber- und Unterstützungsmodell, Teamkapazität, grober v1-Umfang und erste Aufwandsspanne dokumentiert; Entscheidung zum Start von Phase 0 |
| 0. Fachkonzept | Aufgaben, Berechtigungsmatrix, Patientenzuweisung, Archiv, ambulante Abläufe und v1-Funktionsumfang mit Fachpersonen bestätigt; Datenschutz und Zweckbestimmung geklärt; Aufwandsschätzung fortgeschrieben |
| 1. Architekturprototyp | Compose auf amd64 und arm64; TLS/VPN-Testumgebung, beide Apps, getrennte Datenbanken, Identitätsdienstvergleich, Login und gezielter Rechteentzug funktionieren |
| 2. Fundament | Repository, CI, OpenAPI, Designsystem, Auditbasis, Dokumentenspeicher, Fehlerbehandlung und Backup-/Restore-Probe stehen |
| 3. Verwaltung | Einrichtung, Stationen, Benutzerlebenszyklus, App-Rechte, Patientenaufnahme und Zuweisung; geprüfte Rechte- und Archivabläufe |
| 4. Pflegedoku | Freigegebener Kernumfang der Pflegefunktionen neu aufgebaut; Anordnungen als ersten vollständigen Ablauf mit Pflegekräften testen und Klicks sowie Zeiten vergleichen; keine doppelte Benutzer-/Patientenverwaltung. Sturz-Assistent und Textbausteine nur nach gesonderter Umfangs-, Aufwands- und Freigabeentscheidung |
| 5. Integration | App-Zugänge und Patientenzugriff in allen Kombinationen getestet; Ausfälle, Sperrungen, Dokumentenrechte und Wiederherstellung geprüft |
| 6. UX und Marke | Website, Login, Hilfe und Dokumentation auf Savary Care; responsive und barrierearm anhand der vorliegenden Skizzen überprüft |
| 7. Pilot und Freigabe | Pilot mit synthetischen Daten, Sicherheits-/Datenschutzprüfung, fachliche Abnahme, Lasttests und dokumentierter Betrieb; danach kontrollierte Entscheidung über Echtdaten |
| 8. Desktop | Windows-/Linux-Prototyp und Paketierung; Store- und Updateprozesse nach erfolgreichem Browserbetrieb |
| 9. Später | Android-App, Offline-Konzept, mehrere Einrichtungen und weitere Anwendungen wie Dienstplanung, Abrechnung oder Medikamente richten jeweils gesondert spezifizieren und freigeben |

Dies ist die Reihenfolge der fachlichen Abhängigkeiten, kein Zeitplan.
Eine ausdrücklich unsichere erste Aufwandsspanne steht bereits in der
[Entscheidungsvorlage](./entscheidungsvorlage-savary-care.md#aufwand-und-kapazität).
Vor Phase 0 Teamkapazität und Umfang entscheiden, die Schätzung nach
Fachkonzept und Prototyp anhand eigener Messwerte aktualisieren und erst
danach belastbare Termine ableiten. Eine Versionsnummer `1.0.0` erst nach
erfüllten Produktivkriterien vergeben; der aktuelle Branchname ist keine
Freigabe.

## 12. Prüf- und Abnahmekatalog

- **Rechte:** keine App-Freigabe, nur Verwaltung, nur Pflegedoku und beide
  Apps; erlaubte und verbotene Aktionen; fremde Stationen und Patienten;
  direkte API-/Dokumentenaufrufe; deaktivierter Benutzer und Rechteentzug.
- **Ausfälle:** Verwaltungsdienst, Identitätsdienst, Datenbank und
  Dokumentenspeicher jeweils gezielt ausfallen lassen; sichere Fehlermeldung,
  kein unberechtigter Zugriff und keine Erfolgsmeldung bei Datenverlust.
- **Fachlichkeit:** Referenzfälle für Medikamentenreichweite, Dosierungen,
  Zeitbereiche, Wundverläufe, Korrekturen, Historie und Druckansichten mit
  Pflegefachpersonen bestätigen; das Notfallverfahren einschließlich Prüfung
  und Nachdokumentation vor Freigabe testen. Den Sturz-Assistenten, falls in
  v1 enthalten, vor dessen Freigabe gesondert testen.
- **Daten:** Installation ohne Testdaten, Upgrades, Sicherung und vollständige
  Wiederherstellung von Datenbanken, Dateien, Identität und Konfiguration.
  Falls Testdaten später doch benötigt werden: separater Importplan mit
  Sicherung, Validierung und Abgleich, kein automatisches Überschreiben.
- **Plattformen:** Stack auf echter oder geeigneter Testumgebung für beide
  Serverarchitekturen, unterstützte Browser, Tablet-Layouts sowie Windows-
  und Linux-Clients jeweils explizit testen.
- **Leistung:** Als zu prüfende Ziele Patienten- und Ansichtswechsel unter
  einer Sekunde sowie häufige Einträge in höchstens drei Bedienschritten
  untersuchen. Ausgangs- und Endpunkt, Datenumfang, Messbedingungen und
  zulässige Ausnahmen vorab festlegen. Auf älterer Hardware und bei schwachem
  WLAN sowie unter repräsentativer Last testen und mit dem bisherigen Ablauf
  vergleichen; keine Garantien vor erfolgreicher Messung.
- **Updates:** Unterbrechungs- und Rückkehrziele mit repräsentativen Daten,
  Sicherung und Migration messen; Datenkonsistenz und möglichen Datenverlust
  beim Rückweg prüfen.
- **Sicherheit/UX:** überprüfbare Sicherheitskonfiguration,
  Abhängigkeitsscans, manuelle Berechtigungsprüfung, Barrierefreiheit,
  Tastatur- und Touch-Bedienung, Shared-Device-Sitzungswechsel sowie
  unabhängige fachliche Freigabe. Übungsumgebung auf getrennte Datenbanken,
  Zugänge und fehlenden Zugriff auf Produktivdaten testen.

## 13. Offene Entscheidungen vor Umsetzung

1. Betriebsmodell, datenschutzrechtliche Rollen, Support, Haftung,
   langfristige Finanzierung und Teamkapazität vor Phase 0.
2. Sichere Shared-Device-Anmeldung, Benutzerwechsel, Gerätesperre und MFA;
   bis zur Entscheidung keine Badge-/PIN-Abkürzung als Standard.
3. Verbindliche v1-Funktionsliste und Zuordnung aller bestehenden Funktionen;
   Umgang mit Medikamentenberechnungen und fachlicher Verantwortung.
4. Konkrete Rollen-/Rechtematrix, stationsübergreifende Vertretung,
   Patientenzuweisung und gegebenenfalls Notfallzugriff.
5. Dokumentarten, Archivverantwortung, Aufbewahrungsfristen,
   Löschabläufe und Scanner-Verhalten.
6. Zielhardware, gleichzeitige Nutzer, Backup-Ziele, RTO/RPO und
   Betriebsverantwortliche.
7. Tablet-Systeme, unterstützte Browser/Linux-Distributionen, Windows-Store-
   und Linux-Vertriebsweg sowie mögliche Kosten.
8. Designskizzen mit Pflegekräften validieren; Inhalte der öffentlichen bzw.
   internen Savary-Care-Website festlegen.
9. Rechtliche und fachliche Freigaben; spätere Mehrmandantenfähigkeit und
   Offline-Berechtigungsdauer.
10. Leistungs- und Updateziele sowie Messbedingungen, Wartungsfenster und
   sichere Rückkehr bei Schema- oder Datenänderungen.
11. Notfall-PDFs: Inhalt, Schutz und Aktualisierung, Ausdrucke, Zuständigkeiten
    und Nachdokumentation; v1-Aufnahme fachlich und datenschutzrechtlich
    freigeben.
12. Sturz-Assistent, Arztkommunikation und spätere Medikamentenschrank-
    Anwendung einschließlich fachlicher Regeln und möglicher
    Medizinprodukte-Einordnung.
13. Identitätsdienst nach Prototypvergleich und fortgeschriebene
    Aufwandsschätzung nach Umfangsentscheidung.

## 14. Quellen und technische Referenzen

- [Keycloak: Guides und OIDC](https://www.keycloak.org/guides)
- [Keycloak: unterstützte Konfigurationen](https://www.keycloak.org/server/supported-configurations)
- [Authentik: Dokumentation](https://docs.goauthentik.io/)
- [Tauri 2: Plattformvoraussetzungen](https://v2.tauri.app/start/prerequisites/)
- [Microsoft: Einstieg in den Microsoft Store](https://learn.microsoft.com/en-us/windows/apps/publish/get-started)
- [Microsoft: Win32-Anwendungen im Store](https://learn.microsoft.com/en-us/windows/apps/distribute-through-store/how-to-distribute-your-win32-app-through-microsoft-store)
- [DSGVO im EU-Recht](https://eur-lex.europa.eu/eli/reg/2016/679/oj)

Alle externen Plattform-, Lizenz- und Storebedingungen vor Umsetzung und
Veröffentlichung erneut prüfen.
