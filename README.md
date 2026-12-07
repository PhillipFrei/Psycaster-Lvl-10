# Psycaster Level 1–10

Konzept für eine eigenständige RimWorld-1.7-Psycaster-Mod mit frei wählbaren Psycasts, Archotech-Transzendenz und sichtbaren, dauerhaft wirksamen Fähigkeiten.

**Status:** Planung – noch keine spielbare Mod. **Ziel:** vollständige Version für RimWorld 1.7 mit allen 87 Psycasts und Archotech-Splinter-Boss.

## Konzept

- 10 Psylink-Level; pro Levelaufstieg freie Auswahl eines Psycasts.
- Level 1–6: normale Psylink-Neuroformer.
- Level 7–10: nur transzendierte Psylink-Neuroformer, die vorher mittels Archotech-Mechanik umgewandelt wurden.
- Eigene Psycast-Definitionen in verschiedenen Rollen: Kampf, Heilung, Schutz, Bewegung, Arbeit, Psyfocus, Umwelt und Teleportation.
- Lange, spielrelevante Buffs und Raumkugeln, gut erkennbare Effekte und starke Fähigkeiten mit balancierten Cooldowns.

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

