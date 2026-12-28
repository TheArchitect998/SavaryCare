# Noch nicht veröffentlicht

Branch: `feature/verwaltung-anmeldeoberflaeche`. Issue: nicht angegeben.

## Für Anwender

- Noch keine nutzbaren Pflege- oder Verwaltungsfunktionen.
- An- und Abmeldung sind über die Verwaltungsoberfläche möglich. Beim
  Abmelden wird auch die Sitzung beim Anmeldedienst beendet.
- Die Anmeldeoberfläche zeigt den Sitzungsstatus. Nach längerer Inaktivität,
  einem Sitzungsablauf oder einer fehlgeschlagenen Anmeldung erscheint eine
  verständliche Meldung.

## Für Betreiber

- Für die lokale Verwaltungsanmeldung muss in Pocket ID ein vertraulicher
  Client mit den dokumentierten Callback-Adressen angelegt werden. Seine
  Client-ID und sein Secret gehören in die lokale, nicht eingecheckte `.env`.
- Verwaltungs-Sitzungen enden nach 15 Minuten ohne Aktivität oder absolut
  nach 8 Stunden. Beide Werte sind konfigurierbar.
- Eine lokale Entwicklungsumgebung mit zwei leeren Oberflächen steht bereit.
  Sie ist nicht für Patientendaten oder den produktiven Einsatz geeignet.

## Technisch/Migration

- Getrennte Backends und Frontends für Verwaltung und Pflegedoku,
  PostgreSQL-Datenbanken mit eigenen Konten, Zustandsprüfungen sowie
  Docker-Compose-, Build- und Testgrundlagen ergänzt.
- OIDC Authorization Code mit PKCE, serverseitiger PostgreSQL-Sitzung,
  Data-Protection-Schlüsselring, Anti-Forgery-Logout und Provider-Abmeldung
  für die Verwaltung ergänzt.
- Verwaltungs-Anmeldeoberfläche mit regelmäßiger, nicht
  sitzungsverlängernder Statusprüfung, sicherem Formular-Logout und Schutz vor
  zwischengespeicherten Authentifizierungszuständen ergänzt.
- Authentifizierungsantworten werden nicht zwischengespeichert; Callback- und
  Provider-Ausfälle leiten mit festen lokalen Fehlercodes zur Oberfläche.
- Bei Ausfall des Sitzungsspeichers wird keine Anmeldung bestätigt; Status-
  und Abmeldeversuche enden kontrolliert und ohne Geheimnisse in den Logs.
- Der Verwaltungs-Backend-Port wird nicht auf dem Host veröffentlicht;
  Anmeldung und Health-Prüfungen laufen über den Verwaltungs-Web-Proxy.
- Keine Rollen oder Fachfunktionen ergänzt.
- Gepinnte lokale Pocket-ID-Testinstanz mit Passkey-Konfiguration und separaten
  Persistenzvolumen ergänzt.

## Dokumentation nötig

- Betreiber; lokale Verwaltungsanmeldung über Pocket ID; Ablauf: Client mit
  Callback- und Logout-Callback-URL anlegen, Re-Authentifizierung aktivieren
  und Client-ID sowie Secret lokal konfigurieren; Screenshots: Pocket-ID-
  Client-Einstellungen ohne Secret.
- Anwender; Anmeldung und Abmeldung in der Verwaltung; Ablauf: Anmeldestatus
  prüfen, beim Anbieter anmelden und über die Oberfläche abmelden; Screenshots:
  Anmeldeoberfläche im angemeldeten und abgemeldeten Zustand.
