# Psycaster Level 1–10

Konzept für eine eigenständige RimWorld-1.7-Psycaster-Mod mit frei wählbaren Psycasts, Archotech-Transzendenz und sichtbaren, dauerhaft wirksamen Fähigkeiten.

**Status:** **Preview 0.1 – Build erfolgreich**, noch keine vollständige spielbare Mod. **Ziel:** Version 1.0 mit allen 87 Psycasts und Archotech-Splinter-Boss.

## Erster erfolgreicher GitHub-Actions-Build

- **[GitHub Actions – erfolgreicher Lauf (07.12.2026)](https://github.com/PhillipFrei/Psycaster-Lvl-10/actions/runs/47885199253)**
- Internes **RimWorld-1.7-Testpaket** mit Mod-Ordner `Psycaster-Lvl-10`, gebaut mit **.NET 10** und `Krafs.Rimworld.Ref 1.7.5028`.
- **Vier XML-basierte Psycasts**: Geschwindigkeit I (1), Guidance (2), Arbeitseifer I (3), Arbeitseifer II (5).
- Für die Preview werden vorläufig vorhandene Spiel-Icons verwendet.
- **Nicht vorhanden:** die anderen 83 Fähigkeiten, freie Zauberwahl, Psylink 7–10, Archotech-Neuroformer, Splinter-Boss. **Im-Spiel-Test noch ausstehend**.
- Die konkrete Liste der Abnahmetests steht in **[Entwicklungsstand](docs/Entwicklungsstand.md)**.

**Wichtig:** Das Preview-ZIP ist ein interner Test-Build, **kein Release für Steam Workshop**. Keine originalen RimWorld-DLLs werden mitverteilt.

## Konzept

- 10 Psylink-Level; pro Levelaufstieg freie Auswahl eines Psycasts.
- Level 1–6: normale Psylink-Neuroformer.
- Level 7–10: nur transzendierte Psylink-Neuroformer, die vorher mittels Archotech-Mechanik umgewandelt wurden.
- Eigene Psycast-Definitionen in verschiedenen Rollen: Kampf, Heilung, Schutz, Bewegung, Arbeit, Psyfocus, Umwelt und Teleportation.
- Lange, spielrelevante Buffs und Raumkugeln, gut erkennbare Effekte und starke Fähigkeiten mit balancierten Cooldowns.

## Aktueller Stand – AP1

**[AP1: Technische Umsetzung und Prüfmatrix](docs/Arbeitspaket-1.md)**

- Nach einem Levelaufstieg wird ein zufälliger neuer Psycast zugunsten einer freien Level-Auswahl entfernt; offene Auswahlrechte überleben Speichern und Laden.
- Normale Neuroformer sind bei Level 6 begrenzt. Ein Level-6-Psycaster kann einen normalen Neuroformer durch einen unterbrechbaren, 18.000 Ticks langen Archotech-Kanalisierungsauftrag transzendieren.
- Transzendierte Neuroformer erhöhen bestehende Psylinks von Level 6 bis höchstens 10. Level 7–10 erhalten zusätzliche Entropie-Stat-Stufen.
- Ein Auswahlfenster erscheint nach dem Aufstieg; bei Abbruch bleibt die Auswahl über einen Pawn-Gizmo verfügbar.
- Es sind weiterhin nur **vier** Testzauber definiert; die 83 anderen Zauber und Splinter-Mechanik bleiben AP2–AP6.
- **Teststatus:** Builds und XML-Tests sind nicht gleichbedeutend mit Spieltests; die Integration in RimWorld 1.7 muss geprüft werden.

## Aktueller Entwicklungsplan

**[Erste vollständige Version – Entwicklungs- und Testplan](docs/Implementierungsplan-1.7.md)**

## Aktuelle Planungsdatei

**[Vollständiger geplanter Zauberkatalog und Mechanik](docs/Zauberplanung.md)**

**[Analyse der bereits vorhandenen Änderungen aus den neuen ZIP-Archiven](docs/Importierte-Anpassungen.md)**: neuere Werte für Gamma Ray, Gravity Pulse, Reverse Gravity, Perfect Skip, Psychic Healing, Learn, Timeshunt, Mind Control u. a. Der Nutzer hat mitgeteilt, dass einige Änderungen getestet wurden; konkrete Testprotokolle sind nicht enthalten.

Die Liste ist ein **Entwurf**. Zahlen in der Planung sind Zielwerte, keine bereits implementierten oder getesteten Funktionen.

## Technische Leitlinien

- Basis: RimWorld 1.7 + Royalty.
- C# für eigene Effekte und Auswahl-/Neuroformerlogik, XML für AbilityDefs, Hediffs und Balancing, Harmony nur wo nötig.
- Steam-Workshop-Mods aus dem bereitgestellten Referenzarchiv dienen der Analyse; wir verteilen keine fremden DLLs, Texturen oder ungeprüft kopierten Quellcodes.
- Die vorhandenen Anpassungen im Projekt [Cooler-Psycasts-Tweaks](https://github.com/PhillipFrei/Cooler-Psycasts-Tweaks) dienen als technische Referenz, insbesondere Learn, Reverse Time, Gamma Ray, Gravity Pulse, Reverse Gravity und Unmake.
- Die fertige Mod soll per GitHub Actions gebaut und als installierbarer ZIP-Ordner bereitgestellt werden. **1.6-Quellen und die vorhandene 1.6-Spielversion sind Referenz, kein Nachweis für 1.7-Lauffähigkeit.**

## Geplante Umsetzung

1. Grundgerüst, Level 1–10, freie Auswahl und Neuroformer-Transzendenz für 1.7.
2. Buffs, Zustands-/Heilungslogik, Umweltkugeln und grafische Effekte.
3. Kampf-, Schild-, Teleport- und Flächeneffekte.
4. Archotech-Splinter-Boss, sämtliche 87 Fähigkeiten, Balancing, Savegame-Sicherheit und GitHub-Release erst nach Spieltests.

