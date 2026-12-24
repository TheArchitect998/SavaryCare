# ADR 0001: Getrennte Anwendungen im lokalen Grundgerüst

Status: für den Entwicklungsprototyp entschieden

## Kontext

Verwaltung und Pflegedoku haben unterschiedliche fachliche Zuständigkeiten.
Das Grundgerüst soll ohne Fachfunktionen lokal startbar sein. Die in der
Gesamtplanung vorgeschlagene endgültige Betriebsarchitektur ist noch offen.

## Entscheidung

Jede Anwendung erhält ein eigenes ASP.NET-Core-Backend, ein eigenes
React-Frontend und eine eigene PostgreSQL-Datenbank mit eigenem Konto. Ein
PostgreSQL-Server stellt beide Datenbanken bereit. Nur die technische
Implementierung der Health-Endpunkte ist gemeinsam; sie enthält keine
fachlichen Datenbankzugriffe. Compose veröffentlicht die Entwicklungsdienste
nur auf localhost. Eine Bereitschaftsprüfung verbindet sich ausschließlich
mit der Datenbank der jeweiligen Anwendung.

## Alternativen

Ein gemeinsames Frontend wäre zunächst kleiner, würde aber die zwei
Oberflächen weniger deutlich abgrenzen. Zwei PostgreSQL-Server würden die
Isolation verstärken, erhöhen aber den lokalen Betriebsaufwand. Beide
Alternativen können später erneut bewertet werden.

## Konsequenzen

Die Anwendungen können unabhängig weiterentwickelt werden; zwei Frontends
verursachen zunächst etwas doppelten Aufbau. Der gemeinsame Datenbankserver
ist eine gemeinsame Ausfallstelle. Datenbankkonten ersetzen keine
Anwendungsberechtigungen. Anmeldung, geschützte Operationen,
Produktivkonfiguration, TLS, Backup und Wiederherstellung sind nicht
implementiert und vor einem produktiven Einsatz gesondert zu entscheiden.
