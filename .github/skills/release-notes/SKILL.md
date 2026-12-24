---
name: release-notes
description: Erstellt oder ergänzt Release-Notizen für Savary Care. Verwenden beim Abschluss eines Features oder Fixes, vor einem Pull Request oder wenn nach Release-Notes gefragt wird.
---

# Release-Notizen

1. Änderungen des Branches gegenüber dem Zielbranch ansehen (Diff und Commits).
2. Prüfen, ob etwas anwenderwirksam ist (Anwender oder Betreiber merken es).
   Wenn nicht: kurz begründen und keinen Eintrag erfinden.
3. Zieldatei bestimmen: `release-notes/<version>.md` aus Branch- oder
   Milestone-Name, sonst `release-notes/_unreleased.md`.
4. Vorhandene Einträge ergänzen, nicht überschreiben oder doppeln.
5. Diese Sektionen verwenden:

```markdown
## Für Anwender
## Für Betreiber
## Technisch/Migration
## Dokumentation nötig
```

Regeln:

- Die ersten beiden Sektionen aus Anwendersicht, ohne Entwicklerjargon.
- Leere Sektionen mit "Keine" füllen.
- Unter "Dokumentation nötig": Rolle, Funktion, geänderter Ablauf, Screenshots.
- Issue und Branch nennen. Unbekannte Referenzen nicht erfinden.
- Keine personenbezogenen Daten oder Geheimnisse.
