# Noch nicht veröffentlicht

Branch: `feature/grundgeruest`. Issue: nicht angegeben.

## Für Anwender

- Noch keine nutzbaren Pflege- oder Verwaltungsfunktionen.
- Keine Änderungen am Anmeldeablauf; Anmeldung und Abmeldung sind noch nicht
  implementiert.

## Für Betreiber

- Eine lokale Entwicklungsumgebung mit zwei leeren Oberflächen steht bereit.
  Sie ist nicht für Patientendaten oder den produktiven Einsatz geeignet.
- Eine separate Pocket-ID-Testinstanz wird fuer die spaetere OIDC-Anmeldung
  vorbereitet. Der erste Schritt enthält noch keine Fach-, Login- oder
  Logout-Funktionen.

## Technisch/Migration

- Getrennte Backends und Frontends für Verwaltung und Pflegedoku,
  PostgreSQL-Datenbanken mit eigenen Konten, Zustandsprüfungen sowie
  Docker-Compose-, Build- und Testgrundlagen ergänzt.
- Noch keine Anmeldung, Rechte, Fachfunktionen oder Migrationen.
- Gepinnte lokale Pocket-ID-Testinstanz mit Passkey-Konfiguration und separaten
  Persistenzvolumen ergänzt.

## Dokumentation nötig

- Keine. Das Grundgerüst ist ausschließlich für die lokale Entwicklung;
  eine öffentliche Betriebs- oder Anwenderdokumentation ist dafür nicht
  vorgesehen.
