# Savary Care – Priorisierte Entscheidungsvorlage

Stand: 23.12.2026 · Status: Entwurf, alle Entscheidungen offen

Ergänzung zur [Gesamtplanung](./planung-savary-care.md). Die Empfehlungen
sind Vorschläge, keine Beschlüsse oder Rechtsberatung. Verantwortliche,
Termine und Freigaben müssen noch benannt beziehungsweise dokumentiert werden.

## Prioritäten und Entscheidungspunkte

| Priorität | Entscheidung | Spätestens | Empfehlung | Beteiligte |
|---|---|---|---|---|
| P0 | Betriebs-, Support- und Verantwortungsmodell | Vor Phase 0 | Betrieb und Vertretung durch Einrichtung oder beauftragten Dienstleister schriftlich planen; rechtliche Rollen getrennt prüfen | Projektleitung, Einrichtung, Datenschutz-/Rechtsberatung, gegebenenfalls Dienstleister |
| P0 | Teamkapazität, Budget und grober v1-Umfang | Vor Phase 0 | Kleinen Kernumfang und verfügbare Stunden verbindlich festlegen; erste Schätzung unten als Plausibilitätsprüfung verwenden | Projektleitung, Entwicklung, Pflegevertretung |
| P0 | Gesamtbudget und Finanzierung | Vor Phase 0 | Einmalige und laufende Kosten mit Verantwortlichen und Kostenspannen erfassen; Finanzierung und Reserven klären | Projektleitung, Einrichtung, gegebenenfalls Dienstleister |
| P1 | Sichere Anmeldung an gemeinsamen Geräten | Vor Gestaltung bzw. Umsetzung der Anmeldung | Persönliche Anmeldung und sichere Gerätesperre als Ausgangspunkt; Badge/PIN erst nach Sicherheitskonzept und Test | IT-Betrieb, Datenschutz, Pflegevertretung |
| P1 | Rechte und Patientenzuweisung | Vor Implementierung geschützter Abläufe | Eine prüfbare Matrix für App-Zugang, Aktion, Station und Patient vereinbaren; standardmäßig verweigern | Einrichtung, Pflegevertretung, Administration, Datenschutz |
| P1 | Identitätsdienst | Vor Festlegung der Implementierung | Keycloak und Authentik mit denselben Tests und auf Zielhardware vergleichen | Entwicklung, IT-Betrieb |
| P1 | Sturz-Assistent und Arztkommunikation | Vor Aufnahme in v1 und Umsetzung | Kernumfang separat entscheiden; Zweckbestimmung, fachliche Verantwortung und mögliche Medizinprodukte-Einordnung prüfen | Pflegevertretung, Einrichtung, fachliche und rechtliche Beratung |
| P1 | Notfallverfahren und Notfall-PDF | Vor Pilot mit Echtdaten; vor Aufnahme eines PDFs in v1 | Ausfallverfahren zuerst festlegen; PDF nur nach dokumentierter fachlicher **und** Datenschutzfreigabe | Einrichtung, Pflegevertretung, IT-Betrieb, Datenschutz |
| P1 | Übungs- und Schulungsumgebung | Vor Einsatz eines Übungsmodus | Eigene technisch getrennte Umgebung mit synthetischen Daten und nachgewiesener Isolation | Entwicklung, IT-Betrieb, Schulungsverantwortliche |
| P2 | Dokumentenarchiv, Aufbewahrung und Löschung | Vor Implementierung und Echtdaten | Dokumentarten, Zugriff, Fristen, Löschprozesse und Scanner-Ausfall gemeinsam festlegen | Einrichtung, Datenschutz-/Rechtsberatung, IT-Betrieb |
| P2 | Betrieb, Backup und Updateziele | Vor Pilot mit Echtdaten | RTO/RPO und Verantwortliche festlegen, Wiederherstellung und Update-/Rückweg praktisch testen | Einrichtung, IT-Betrieb |
| P2 | Design, Geräte und Leistungsziele | Vor verbindlicher UX-Abnahme | Skizzen mit Pflegekräften testen; Zielgeräte und Messbedingungen festlegen | Pflegevertretung, Entwicklung, Einrichtung |
| P3 | Desktop, Android, Offline und weitere Anwendungen | Jeweils vor Beginn der Erweiterung | Nachrangig zum sicheren Web-Kern getrennt spezifizieren und schätzen | Projektleitung, Entwicklung, Einrichtung |

P0 blockiert den Start von Phase 0; P1 ist vor dem jeweils genannten Schritt
zu entscheiden. P2/P3 sind nicht pauschal unwichtig: Die genannten
Freigabegrenzen gelten unabhängig von der Priorität. Ein technischer
Prototyp mit ausschließlich synthetischen Daten ist keine Freigabe für
Echtdaten.

## P0: Betrieb und langfristige Verantwortung

**Empfehlung:** Für den geplanten Pilot eine Einrichtung und eine konkret
benannte technische Betriebsverantwortung auswählen. Betrieb durch die
Einrichtung oder einen beauftragten Dienstleister ist möglich; weder
Open-Source-Lizenz noch Selbst-Hosting bestimmen automatisch die
datenschutzrechtlichen Rollen.

Vor Phase 0 mindestens dokumentieren:

- Wer stellt Server, VPN, Zertifikate, Backups, Überwachung und Updates bereit?
  Wer vertritt diese Person bei Abwesenheit und entscheidet bei Ausfällen?
- Wer nimmt Sicherheitsmeldungen entgegen, untersucht Vorfälle, informiert
  Betroffene und hält Updates sowie Abhängigkeiten aktuell?
- Welcher Support ist realistisch verfügbar: Kontaktweg, Zeiten,
  Reaktionsziele, Eskalation und Notfallhilfe? Keine Zusagen ohne Kapazität.
- Wer trägt laufende Kosten und wie werden Wartung und Weiterentwicklung ohne
  Abo-Stufen langfristig finanziert? Welche Alternative gibt es bei
  Einstellung des Projekts oder Ausfall einer Einzelperson?
- Welches Gesamtbudget ist verfügbar, einschließlich externer Fach- und
  Rechtsberatung, Hardware, Hosting, Werkzeuge, Store-Veröffentlichung und
  Betrieb? Auch bei Eigenleistung Zeit und Folgekosten sichtbar machen.
- Wie erfolgen Datenexport, Übergabe, Rückgabe und sichere
  Außerbetriebnahme? Welche Haftungs- und Vertragsfragen sind zu prüfen?
- Wer ist nach tatsächlichen Aufgaben datenschutzrechtlich verantwortlich,
  wer gegebenenfalls Auftragsverarbeiter? Rechtsberatung klärt gegebenenfalls
  Verträge, AV-Verhältnisse und regulatorische Pflichten.

**Freigabe:** Vor Phase 0 genügt ein dokumentierter, mit den Beteiligten
abgestimmter Vorschlag und eine Startentscheidung. Vor einem Pilot mit
Echtdaten müssen Betrieb, Vertretung, Verträge, Datenschutz und fachliche
Verantwortung tatsächlich verbindlich geklärt sein.

## P0: Umfang und Ressourcen

**Empfehlung für eine erste Abgrenzung:** Web-Anwendung über VPN, gemeinsame
Anmeldung, getrennte App-Rechte, Verwaltung von Benutzern, Stationen,
Patienten und Zuweisungen sowie ein fachlich abgestimmter Pflege-Kern mit
Anordnungen als erstem durchgängig getesteten Ablauf. Sicherer Betrieb,
Prüfungen und Wiederherstellung sind keine optionalen Zusatzfunktionen.
Welche weiteren vorhandenen Pflegefunktionen für einen realen Pilot
unverzichtbar sind, muss eine Pflegefachperson bestätigen; ohne diese
Entscheidung ist der Kern **nicht** produktions- oder pilotfähig.

Der volle Sturz-Assistent mit Textbausteinen und Arztmitteilung, mehrere
Farbthemen, Visitenmodus und umfangreiche Schulungsvideos sind zunächst
optionale Umfangsblöcke, keine zugesagten Bestandteile. Ein Notfall-PDF ist
nur nach fachlicher und Datenschutzfreigabe möglich; ein Ausfallverfahren
bleibt unabhängig davon erforderlich. Desktop, Android-App, Offline-Arbeit,
Mehrmandantenfähigkeit, direkte KIM-Anbindung und „Medikamente richten“
werden separat geplant.

Für jeden Block in Phase 0 festhalten: Muss für Pilot / später / ausgeschlossen,
fachliche Abnahme, Abhängigkeiten, Aufwandsspanne und Auswirkungen auf
Datenschutz und Betrieb. Der vorhandene Funktionsumfang darf nicht still
vorausgesetzt oder vollständig gestrichen werden.

### P0: Budget und Finanzierung

Vor Phase 0 für jede Position einen Kostenträger, eine grobe Spanne und die
Finanzierungsquelle erfassen; noch unbekannte Beträge ausdrücklich als
**offen** markieren, nicht als null:

| Kostenblock | Einmalig / laufend | Betrag und Kostenträger |
|---|---|---|
| Server, Testgeräte, Ersatzhardware und VPN | beides | offen |
| Hosting, Strom, Backups, Überwachung und Updates | laufend | offen |
| Externe Pflegefach-, Datenschutz-, Rechts- und Sicherheitsberatung | beides | offen |
| Entwicklungswerkzeuge und Copilot-Nutzung | laufend | offen |
| Store-Konten, Paketierung und gegebenenfalls Zertifikate | beides | offen |
| Support, Vertretung und laufende Wartung | laufend | offen |
| Reserve für Risiken und unerwartete regulatorische Anforderungen | beides | offen |

Vor Echtdaten die Annahmen mit konkreten Angeboten und tatsächlichen
Betriebsverantwortlichen überprüfen. Aus Arbeitsaufwand allein lässt sich
ohne Stundensätze und verfügbare Eigenleistung kein Gesamtbudget ableiten.

### Aufwand und Kapazität

**Grobe Modellschätzung, kein Angebot und keine Zusage:** Die folgende Spanne
ist eine erste Plausibilitätsannahme ohne eigene Messwerte, Erfahrungswerte
des konkreten Teams oder bestätigte Funktionsmatrix. Ein Personentag (PT)
entspricht hier acht Stunden aktiver Arbeit. Sie bezieht sich ausschließlich
auf den oben beschriebenen kleinen Web-Kern und einen Pilot mit synthetischen
Daten; nicht auf alle bisherigen Pflegefunktionen oder eine
Produktivfreigabe. Die gesamte Spanne kann sich nach der Fachkonzeption
erheblich nach oben oder unten ändern.

| Arbeitspaket | Grobe Spanne in PT |
|---|---:|
| Betriebskonzept, Fachklärung und Priorisierung | 10–20 |
| Architekturprototyp und Identitätsdienstvergleich | 15–30 |
| Fundament, CI, Multi-Arch-Stack und Entwicklungsumgebung | 20–40 |
| Anmeldung, Benutzerlebenszyklus und Berechtigungen | 20–40 |
| Verwaltung: Stationen, Patienten und Zuweisungen | 25–50 |
| Pflege-Kern und durchgängiger Anordnungsablauf | 30–60 |
| UI-Grundsystem und responsive Kernansichten | 10–20 |
| Integration, Sicherheitstests, Fehlerbehandlung | 20–40 |
| Backup/Restore, Betriebshandbuch und Pilotvorbereitung | 15–30 |
| Fachliche Abstimmung, synthetische Testfälle und Basisschulung | 10–20 |
| **Zwischensumme** | **175–350** |
| **Illustrativer Risikopuffer: 30 %** | **52,5–105** |
| **Gesamtkorridor** | **227,5–455** |

Der Puffer von 30 % liegt beispielhaft innerhalb einer vorsorglich gewählten
Spanne von 25–35 %; er ist eine Rechenannahme und keine statistische Sicherheit
und deckt nicht automatisch unbekannte regulatorische oder fachliche
Zusatzarbeiten.
Alle Pakete sind einmal angesetzt; externe Fach- und Rechtskosten, Hardware,
Hosting, Store-Gebühren und laufender Support sind nicht beziffert. Zeit für
externe Freigaben, Beschaffung und Wartezeiten ist nicht enthalten. Reale
Patientendaten, vollständige Übernahme aller Bestandsfunktionen, aufwendige
Notfall-PDFs, Sturz-Assistent, Desktop-/Android-Apps und Offline-Funktion sind
nicht enthalten und müssen bei Aufnahme zusätzlich geschätzt werden.

Rechenbeispiel: Bei einer verfügbaren Person und durchschnittlich **2,5
produktiven PT pro Woche** entsprechen 227,5–455 PT rein rechnerisch
**91–182 Wochen**. Das ist keine Terminzusage: Urlaub, Krankheit,
Koordination, parallele Aufgaben, fachliche Verfügbarkeit und Wartezeiten
können die Kalenderdauer weiter erhöhen. Mehr Personen verkürzen sie nicht
automatisch proportional. Vor Phase 0 tatsächliche Kapazität in Stunden pro
Woche, Rollen und Budget eintragen; nach Fachkonzept und Prototyp anhand von
Ist-Zeiten neu schätzen.

### Copilot und mögliche Beschleunigung

Das Projekt setzt stark auf Vibe Coding und Copilot; große Teile der
Implementierung, Tests und Dokumentation sollen KI-gestützt entstehen. Das
kann die Entwicklungszeit erheblich verkürzen. Die obige Modellschätzung
ist jedoch **nicht anhand dieses Arbeitsstils kalibriert**: Sie ist weder
ein belastbarer Wert für KI-gestützte Entwicklung noch bereits um einen
bestimmten KI-Rabatt reduziert.

Aufgaben wie Fachabstimmung, Sicherheitsprüfung, Datenschutz, Freigaben,
Betrieb und Tests bleiben notwendig; auch generierte Ergebnisse müssen
verstanden und überprüft werden. Im ersten Prototyp für mehrere
repräsentative Aufgaben Umfang und gesamte Arbeitszeit einschließlich
Prompts, Überarbeitung, Reviews, Tests und Fehlerkorrektur erfassen und
gegebenenfalls mit vergleichbaren eigenen Arbeiten ohne Copilot vergleichen.
Danach die betroffenen Arbeitspakete separat nachschätzen; keine pauschale
Reduktion für das ganze Projekt annehmen. Ausschließlich freigegebene,
synthetische Daten verwenden, keine Patientendaten oder Geheimnisse an
KI-Dienste senden.

### Beschlussvarianten bei zu hoher Dauer oder zu hohem Budget

Vor Phase 0 eine Variante auswählen und nach den ersten gemessenen
Prototypergebnissen erneut prüfen:

1. **Kernumfang weiter verkleinern:** Nur einen fachlich sinnvollen,
   synthetischen Pilotablauf umsetzen; weitere Funktionen später bewerten.
   Sicherheits- und Datenschutzanforderungen nicht streichen.
2. **Kapazität erhöhen:** Zweite Person oder externe Hilfe für klar
   abgegrenzte Aufgaben einplanen; Kosten, Abstimmung und Verantwortlichkeit
   berücksichtigen. Keine proportionale Zeitersparnis unterstellen.
3. **Stack vereinfachen:** Nach Prototyp und Sicherheitsprüfung die Zahl
   der Bausteine oder den Neuaufbau reduzieren; etwa bestehende Komponenten
   gezielt weiterentwickeln statt alles neu zu schreiben.
4. **Projektalternative wählen:** Bestehende geeignete Open-Source-Lösung
   prüfen, Zusammenarbeit suchen oder das Vorhaben verschieben beziehungsweise
   einstellen, falls Betrieb, Budget oder Sicherheit nicht tragfähig sind.

Ein Copilot-beschleunigter Prototyp kann die Entscheidung beeinflussen, ersetzt
aber nicht die Prüfung von Gesamtaufwand, Budget und Betriebsfähigkeit.

## P1: Authentifizierung und Identitätsdienst

**Shared Devices:** Vorerst persönliche Anmeldung und Gerätesperre vorsehen.
Badge/PIN ist optional zu untersuchen, nicht automatisch ein Ersatz für MFA.
Vor einer Freigabe Angriffsmodell, Gerätebindung, PIN-Schutz und
Fehlversuche, unbeaufsichtigte Geräte, schnelles Sperren, Sitzungswechsel,
Rechteentzug, verlorene Badges und Nachvollziehbarkeit testen. Die konkrete
Freigabe erfolgt mit Betrieb, Datenschutz und Pflegevertretung.

**Keycloak oder Authentik:** Beide mit denselben synthetischen End-to-End-
Fällen vergleichen: Anmeldung per OIDC/PKCE, Benutzeranlage/-sperre per API,
MFA, Sitzungsentzug, App-Rechte, Wiederherstellung, Upgrade, Ressourcenbedarf
und Installations-/Wartungsaufwand auf amd64 und arm64. Lizenz,
Support-Lebenszyklus, Dokumentation und konkrete Versionen prüfen. Eine
Auswahl setzt voraus, dass die Sicherheits- und Integrationsanforderungen
erfüllt sind; geringerer Aufwand allein reicht nicht. Keine pauschale Annahme,
dass eine Alternative besser oder leichter zu betreiben ist.

## P1: Fachlichkeit und Notfallverfahren

**Sturz und Arztkommunikation:** Vor Aufnahme in v1 den minimalen Ablauf
abgrenzen: nur strukturierte Erfassung, zusätzliche Berichtsentwürfe,
Wunddokumentation oder eine Arztmitteilung? Aufwand und Risiken je Variante
separat schätzen. Fachpersonen definieren erforderliche Prüfung und Freigabe.
Die Zweckbestimmung und mögliche Medizinprodukte-Einordnung werden vor
Umsetzung rechtlich geprüft. Die Einrichtung bestätigt schriftlich, wer
Mitteilung, Empfänger und sicheren Fax-/KIM-Versand prüft und verantwortet;
weitere technische oder vertragliche Verantwortlichkeiten gesondert klären.

**Notfall-PDF:** Zuerst ein Ausfallverfahren ohne PDF festlegen. Danach
Notwendigkeit und minimalen Inhalt mit Pflege und Datenschutz prüfen; für den
Pilot beispielsweise eine Version ohne Patientenverfügung untersuchen.
Auch diese Version erfordert dokumentierte fachliche und Datenschutzfreigabe.
Ohne beide Freigaben kein PDF. Bei Genehmigung Schutz, Zugriff,
Aktualisierungsfrequenz, Umgang mit veralteten Daten, verschlossene Ausdrucke,
Vernichtung, Geräteverlust und das Nachtragen von Papiereinträgen festlegen.
Ausgedruckte oder exportierte Kopien lassen sich bei Rechteentzug nicht
unmittelbar widerrufen.

**Übungsmodus:** Ausschließlich synthetische Daten, getrennte Umgebung mit
eigener Datenbank, getrennten Zugangsdaten, Berechtigungen und Dateispeichern.
Isolation und fehlenden Zugriff auf Produktion technisch testen; eindeutige
Kennzeichnung ergänzt, ersetzt aber nicht die Trennung.

## Dokumentation einer Entscheidung

Für jeden Beschluss festhalten:

- **Thema und gewählte Option:** offen
- **Begründung und verworfene Alternativen:** offen
- **Verantwortlich und fachlich/datenschutzrechtlich beteiligt:** offen
- **Datum und Geltungsbereich:** offen
- **Voraussetzungen, Risiken, Folgekosten und Prüftermin:** offen
- **Auswirkung auf Umfang, Schätzung und Meilensteine:** offen

Die Beschlüsse anschließend in der Gesamtplanung nachziehen; offene Punkte
bleiben bis zur tatsächlichen Entscheidung als offen gekennzeichnet.
