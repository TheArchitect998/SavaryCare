---
name: rechte-check
description: Prüft die serverseitige Berechtigung bei Savary Care. Verwenden bei neuen oder geänderten Endpunkten, Downloads, Exporten, internen APIs, Rollen oder Patientenzuweisungen, auch im Code-Review.
---

# Rechte-Check

Für jede betroffene geschützte Operation serverseitig prüfen:

1. Identität vorhanden und aktiv (nicht gesperrt)
2. Zugang zur jeweiligen App
3. Recht für genau diese Aktion
4. Erforderliche Stationszuweisung
5. Erforderliche Patientenzuweisung
6. Standard ist Verweigern, auch wenn die Autorisierungsprüfung ausfällt
7. Bei Dienst-zu-Dienst-Aufrufen wird die handelnde Person geprüft
8. Fehlermeldungen und Logs verraten keine Gesundheitsdaten

Tests ergänzen und ausführen: erlaubt, nicht angemeldet, gesperrt, falsche
Rolle, fremde Station, fremder Patient, entzogenes Recht,
Autorisierungsprüfung nicht erreichbar.

Ergebnis als Tabelle ausgeben: Operation, Prüfung, Fundstelle, Test, Status.
Nicht Geprüftes als "offen" markieren. Fehlende Anforderungen erfragen, nicht
annehmen. Dieser Check ersetzt kein menschliches Sicherheitsreview.
