# Historischer Entwicklungsstand – Preview 0.1

**Archivierter Stand der ersten Preview. Aktuelle Umsetzung:** [AP1](Arbeitspaket-1.md) und [AP2](Arbeitspaket-2.md) mit 28 von 87 Psycasts. Die nachfolgenden Aussagen beziehen sich ausschließlich auf die **historische Preview 0.1**, nicht auf den heutigen GitHub-Stand.

**07.12.2026.** Dieser Stand enthält die **ersten vier echten XML-basierten Psycasts**: Geschwindigkeit I (Level 1), Guidance (Level 2), Arbeitseifer I (Level 3), Arbeitseifer II (Level 5). Die Effekte verwenden native RimWorld-Komponenten. Es gibt einen C#-Mod-Einstiegspunkt für spätere Systeme. **Keine** der weiteren 83 Fähigkeiten, die freie Levelauswahl oder die Neuroformer-/Splinter-Logik ist schon implementiert.

## Entwicklungsziel

**Version 1.0 muss alle 87 Fähigkeiten vollständig, mit korrekten Namen, Icons, Wirkung, Texten und Tests enthalten.** Preview 0.1 ist nur ein interner Techniktest. Nicht im Steam Workshop veröffentlichen.

## Verifizierte Ausgangsquellen

- RimWorld 1.7: `.NET 10`, Waylith-Engine (Ludeon Release 03.12.2026).
- Krafs.Rimworld.Ref `1.7.5028` von NuGet (RimRef publiziert mit Zustimmung von Ludeon).
- XML-Comp-Typen und Kern-StatDefs wurden anhand der bereitgestellten 1.6-Spielarchive überprüft. Der **1.7-GitHub-Build ist am 07.12.2026 erfolgreich durchgelaufen** (XML-Parse, .NET-10-Kompilierung und ZIP-Paket). **RimWorld-Laufzeit und Spielbalance sind weiterhin ungetestet**. [Build-Nachweis](https://github.com/PhillipFrei/Psycaster-Lvl-10/actions/runs/47885199253).

## Verfügbare Testeffekte

| Fähigkeit | Quelle | Implementierung |
|---|---|---|
| Geschwindigkeit I | Level 1 | `MoveSpeed ×1,25` für 30.000 Ticks |
| Guidance | Level 2 | `GlobalLearningFactor ×2` für 60.000 Ticks |
| Arbeitseifer I | Level 3 | `WorkSpeedGlobal ×1,5` für 60.000 Ticks |
| Arbeitseifer II | Level 5 | `WorkSpeedGlobal ×2` für 60.000 Ticks |

**Testbedarf:** richtige Anzeige im Psycast-Menü, Vanilla-Zuteilung bei Levelanstieg, tatsächlicher Stat-Effekt, Psyfokusverbrauch, Ende und Reload. Die Icons sind für die Preview **vorläufige Vanilla-Icons** und noch keine eigenen Grafiken; zwei Buff-Stufen dürfen im finalen Mod nicht unkontrolliert multiplizieren.

## So testet man den Entwicklungs-Build

1. In GitHub unter **Actions → Build RimWorld 1.7 internal preview** einen erfolgreichen Lauf abwarten oder via **Run workflow** starten.
2. Unter **Artifacts** das ZIP `Psycaster-Lvl-10-RW1.7-preview` herunterladen.
3. Das Archiv entpacken und den enthaltenen Ordner `Psycaster-Lvl-10` in den lokalen RimWorld-Modordner kopieren.
4. Royalty aktivieren und mit einer **gesonderten Testkolonie** prüfen. Bis zur freien Auswahl ggf. DevMode / bestehende Psylink-Fortschritte zum Erlernen der Fähigkeiten verwenden.

**Noch ausdrücklich nicht fertig:** 1.7-Spieltest, alle anderen Zauber, freie Zauberwahl, Levels 7–10, transzendierte Neuroformer, Archotech Splinter, endgültige Icons, Mehrsprachigkeit vollständig, allgemeine Kompatibilität.
