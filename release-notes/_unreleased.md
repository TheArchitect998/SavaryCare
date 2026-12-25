# Noch nicht veröffentlicht

Branch: `feature/verwaltung-oidc-anmeldung`. Issue: nicht angegeben.

## Für Anwender

- Noch keine nutzbaren Pflege- oder Verwaltungsfunktionen.
- Die Verwaltung kann die Anmeldung über die lokale Pocket-ID-Testinstanz
  starten und beendet bei der Abmeldung auch die Sitzung beim Anbieter.
- Eine Anmeldeoberfläche und fachliche Funktionen sind weiterhin nicht
  enthalten.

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
