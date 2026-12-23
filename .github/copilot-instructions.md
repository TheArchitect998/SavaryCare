# Copilot-Anweisungen für Savary Care

## Projekt

Savary Care ist eine geplante Open-Source-Plattform für professionelle Pflege
in Deutschland. Die Dachmarke umfasst zunächst zwei Anwendungen:

- **Savary Verwaltung:** Benutzer, Rechte, Organisationseinheiten,
  Patientenaufnahme, Zuweisungen und Dokumentenarchiv.
- **Savary Pflegedoku:** fachliche Pflegedokumentation und Pflegeabläufe.

Beide Anwendungen sind im regulären Betrieb voneinander abhängig. Weitere
Anwendungen, etwa Dienstplanung oder Abrechnung, sind später möglich.
Die aktuelle Produktplanung und Entscheidungsvorlage im Repository sind die
Grundlage für Umfang und offene Entscheidungen. Vorschläge daraus nicht als
bereits beschlossene oder implementierte Funktionen darstellen.

## Arbeitsweise

- Vibe Coding und Copilot-gestützte Entwicklung stehen im Fokus. Erstelle
  umsetzbare Änderungen, aber behaupte keine garantierte Zeitersparnis.
- Lies vor Änderungen den relevanten Bestand und vorhandene Muster. Ändere nur,
  was für die Aufgabe erforderlich ist; fremde Änderungen nicht überschreiben.
- Bevorzuge verständliche, wartbare Lösungen vor unnötiger Komplexität.
  Nutze etablierte Bibliotheken statt selbst entwickelter Sicherheitsverfahren.
- Stelle Anforderungen und wesentliche Architekturentscheidungen nicht als
  geklärt dar, wenn sie in der Planung noch offen sind. Frage bei
  folgenreichen Unklarheiten nach.
- Ergänze oder aktualisiere direkt betroffene Dokumentation in diesem
  Repository (siehe „Dokumentation“) und gezielte Tests.
  Führe passende Tests und Prüfungen aus; nenne ausdrücklich, was nicht
  überprüft werden konnte.
- Fehlgeschlagene Operationen müssen erkennbar sein. Keine stillen Fehler,
  erfundenen Erfolge oder unsicheren Standardwerte.
- Fachliche, datenschutzrechtliche und sicherheitsbezogene Verantwortung
  verbleibt bei Menschen. Generierter Code muss geprüft und verstanden werden.

## Dokumentation

### Ablageorte

- In diesem Repository liegt die entwicklungsnahe Dokumentation: README,
  Architekturentscheidungen (ADRs), Schnittstellenbeschreibungen,
  Entwicklungs- und Betriebshinweise zum Code.
- Die öffentliche Produktdokumentation (Handbücher, Installation,
  Konfiguration, Website) liegt im Repository `savary-care-site`. Von hier aus
  werden dort keine Dateien bearbeitet.

### Pflicht bei Änderungen

- Code und zugehörige Dokumentation im selben Pull Request ändern.
- Geänderte Konfigurationsoptionen, Umgebungsvariablen, Ports, Schnittstellen,
  Rechte und Datenbankmigrationen immer dokumentieren.
- Folgenreiche Architekturentscheidungen als ADR mit Kontext, Entscheidung,
  Alternativen und Konsequenzen festhalten. Offene Punkte als offen markieren.
- Bedarf für die öffentliche Dokumentation in den Release-Notizen unter
  **Dokumentation nötig** vermerken: betroffene Rolle (Administration,
  Pflegefachkräfte, Pflegehelfer, Betreiber), betroffene Funktion, geänderter
  Ablauf und benötigte Screenshots. Ohne Bedarf „Keine“ eintragen.

### Stil und Inhalt

- Auf Deutsch, verständlich und passend zur Zielgruppe schreiben. Fachbegriffe
  beim ersten Auftreten kurz erklären.
- Nur beschreiben, was tatsächlich umgesetzt ist. Geplantes klar als geplant
  kennzeichnen.
- Befehle und Beispiele vor der Übernahme prüfen; Ungeprüftes benennen.
- Beispiele und Screenshots ausschließlich mit synthetischen Daten erstellen
  und keine Zugangsdaten oder Geheimnisse zeigen.

## Release-Notizen

- In jedem Feature- und Fix-Branch anwenderwirksame Änderungen in
  `release-notes/<version>.md` eintragen. Zielversion aus Branch- oder
  Milestone-Namen ableiten; falls unklar, `release-notes/_unreleased.md` nutzen.
- Sektionen: **Für Anwender**, **Für Betreiber**, **Technisch/Migration** und
  **Dokumentation nötig**. Die ersten beiden Sektionen aus Anwendersicht und
  ohne Entwicklerjargon schreiben.
- Issue und Branch referenzieren; keine Referenzen erfinden. Ein Pull Request mit
  anwenderwirksamen Änderungen ohne Release-Notes-Eintrag wird nicht gemergt.
- Release-Notizen ausschließlich im eigenen Code-Repository bearbeiten.
  Ihre Übernahme in die Dokumentation erfolgt getrennt.

## Architektur und Technologien

- Planungsausgangspunkt sind C# und ASP.NET Core für Backends, TypeScript und
  React für die Weboberfläche sowie PostgreSQL. Die konkrete Ausgestaltung und
  unterstützte Versionen vor Implementierung anhand des Repository-Stands
  und der freigegebenen Planung prüfen.
- Keycloak und Authentik sind **Kandidaten**, keine endgültige Entscheidung.
  Für Anmeldung etablierte OIDC-/OAuth-Mechanismen verwenden; keine eigene
  Authentifizierung oder Kryptografie erfinden.
- Verwaltung und Pflegedoku besitzen klare fachliche Zuständigkeiten und
  kommunizieren über definierte, versionierte Schnittstellen. Eine Anwendung
  greift nicht direkt schreibend auf die Datenbank der anderen zu.
- Serverseitige Berechtigungsprüfung ist verpflichtend; eine gemeinsame
  Anmeldung gewährt nicht automatisch Zugriff auf beide Anwendungen.
- Eine Einrichtung mit mehreren Stationen beziehungsweise ambulanten
  Organisationseinheiten ist der erste Zielbetrieb. Erweiterbarkeit auf
  mehrere Einrichtungen nicht mit fertiger Mandantentrennung verwechseln.
- Web zuerst. Windows- und Linux-Clients verbinden sich mit dem Server;
  Android ist gesondert zu entscheiden. Offline-Arbeit ist nicht Teil von v1.
  Ein gegebenenfalls freigegebenes Notfall-PDF ist eine geschützte Datenkopie,
  keine Offline-Funktion der Anwendung.

## Sicherheit und Datenschutz

- Gesundheitsdaten sind besonders sensibel. Keine echten Patienten- oder
  sonstigen personenbezogenen Daten in Tests, Beispielen, Logs, Screenshots
  oder Dokumentation verwenden. Keine Gesundheitsdaten, Zugangsdaten oder
  sonstigen vertraulichen Informationen an KI-Dienste übermitteln.
- Niemals Passwörter, Tokens, private Schlüssel oder andere Geheimnisse in
  Quellcode, Images oder das Repository aufnehmen. Geheimnisse über dafür
  vorgesehene sichere Betriebsmechanismen bereitstellen.
- Standardmäßig Zugriff verweigern. Jede geschützte Operation serverseitig
  anhand aktiver Identität, App-Zugang, Aktionsrecht sowie erforderlicher
  Stations- und Patientenzuweisung prüfen. Frontend-Ausblendung genügt nicht.
- Bei nicht verfügbarer Autorisierungsprüfung keine geschützten Daten
  freigeben. Sperrungen und Rechteentzug müssen bei der nächsten
  Berechtigungsprüfung wirksam werden.
- Dokumenten-Downloads, Exporte und interne APIs unterliegen denselben
  fachlichen Zugriffsregeln. Dienstidentität ersetzt nicht die Prüfung der
  handelnden Person; ein gemeinsamer API-Schlüssel allein genügt nicht.
- Eingaben serverseitig validieren; sichere Sitzungen, CSRF-Schutz,
  TLS, geeignete Schutzmaßnahmen gegen Missbrauch und sichere Datei-Uploads
  entsprechend der Architektur vorsehen.
- Auditierung, fachliche Ereigniszeiten und Korrekturen nachvollziehbar
  gestalten. Keine manipulationssichere oder qualifizierte elektronische
  Signatur behaupten, sofern sie nicht tatsächlich umgesetzt und geprüft ist.
- Ein Übungsmodus verwendet ausschließlich synthetische Daten und eine
  technisch getrennte Umgebung mit eigener Datenbank, getrennten Zugängen,
  Berechtigungen und Dateispeichern. Isolation testen.
- Rechtsgrundlagen, Aufbewahrung, Datenschutzfreigaben und mögliche
  Medizinprodukte-Einordnung erfordern zuständige Fach- und Rechtsprüfung.
  Keine pauschale Rechts- oder Konformitätszusage machen.

## Pflegefachliche Funktionen

- Medizinische und pflegerische Abläufe mit Fachpersonen abstimmen. Keine
  Diagnosen, Dosierungen, Befunde oder ärztlichen Anordnungen erfinden oder
  ohne fachliche Vorgabe automatisch vorgeben.
- Änderungen an Medikamentenberechnungen und bestehenden Pflegeabläufen mit
  fachlich bestätigten Referenzfällen testen.
- Ein möglicher Sturz-Assistent erstellt nur vorgesehene Entwürfe zur
  menschlichen Prüfung; keine automatische Übernahme oder Versendung.
  Sein Umfang und seine Aufnahme in v1 sind gesondert zu entscheiden.
- Ein Notfallverfahren ist immer erforderlich. Ein optionales Notfall-PDF
  benötigt vor Aufnahme in v1 eine dokumentierte fachliche und
  datenschutzrechtliche Freigabe.
- „Medikamente richten“, direkte KIM-Anbindung und Offline-Synchronisation
  sind spätere, gesondert zu planende Erweiterungen.

## Oberfläche

- Einheitliches Savary-Care-Design mit Petrol- und Blautönen, klarer
  Navigation und eigenständigem Erscheinungsbild; nicht unnötig
  animationsintensiv und auch auf älterer Hardware flüssig.
- Responsive für Desktop, Tablet und Smartphone. Große Touch-Ziele,
  Tastaturbedienung, sichtbaren Fokus, verständliche Fehler und ausreichenden
  Kontrast berücksichtigen; WCAG 2.2 AA ist das Prüfziel.
- Warnungen nicht ausschließlich über Farbe vermitteln. Bei Speichervorgängen
  Fortschritt, Erfolg und Fehler verständlich anzeigen.
- Designskizzen und Funktionen mit Pflegefachpersonen prüfen. Keine
  Bedienbarkeit oder Barrierefreiheit ohne tatsächliche Tests behaupten.

## Betrieb und Qualität

- Ziel ist ein selbst betriebener Docker-Stack für `linux/amd64` und
  `linux/arm64`, erreichbar im lokalen Netz oder über VPN. Beide Architekturen
  tatsächlich testen, nicht nur deklarieren.
- Dienste möglichst nicht privilegiert betreiben, sensible Daten persistent
  und geschützt speichern und keine internen Datenbankports öffentlich
  freigeben.
- Datenbank und Dokumente müssen konsistent gesichert und vollständig
  wiederhergestellt werden können. Updates und Migrationen mit getestetem
  Rückweg planen; keine garantierten Ausfall- oder Wiederherstellungszeiten
  ohne Messung behaupten.
- Automatisierte Tests für fachliche Regeln, Rechte, Patientenzuweisung,
  Fehlerfälle und wichtige Integrationsabläufe ergänzen. Sicherheitskritische
  Fehler nicht zugunsten kürzerer Implementierungszeit übergehen.
- Abhängigkeiten und Container-Images nachvollziehbar versionieren und auf
  Wartung, Lizenz, Sicherheitsstatus und Plattformunterstützung prüfen.
