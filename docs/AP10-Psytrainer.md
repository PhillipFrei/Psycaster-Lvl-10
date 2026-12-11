# AP10 — Psytrainer, Händler und AP9-Gizmos

## Umsetzung

Die RimWorld-Engine erzeugt für jeden der 85 eigenen AbilityDefs genau einen Psytrainer mit `Psytrainer_` vor dem unveränderten Ability-defName, z. B. `Psytrainer_PCL10_Phasing`. AP10 verändert diese automatisch erzeugten Definitionen, statt doppelte ThingDefs anzulegen.

| Level | Marktwert Silber | Auswahlgewicht des Levels |
|---|---:|---:|
| 1 | 1000 | 100 |
| 2 | 2000 | 75 |
| 3 | 3500 | 55 |
| 4 | 5000 | 40 |
| 5 | 7500 | 28 |
| 6 | 10000 | 18 |
| 7 | 15000 | 11 |
| 8 | 20000 | 6 |
| 9 | 30000 | 3 |
| 10 | 50000 | 1 |

Pro neu erzeugtem Sortiment werden 1–3 unterschiedliche eigene Psytrainer angeboten, je ein Exemplar. Zuerst wird ein Level gewichtet gezogen, dann eine darin verfügbare Fähigkeit gleichverteilt. Alle 85 bleiben erreichbar. Die Gewichte gelten je Level, unabhängig von dessen Anzahl an Fähigkeiten; nach jeder Auswahl entfällt das bereits gezogene Item. Level 10 hat beim ersten Zug ca. 0,30 % Wahrscheinlichkeit. Verkaufs- und Kaufpreise können durch Handelsmodifikatoren von den Marktwerten abweichen.

Händler: `Caravan_Outlander_Exotic`, `Base_Outlander_Standard`, `Base_Empire_Standard`, `Empire_Caravan_TraderGeneral`, `Orbital_Empire`, `Orbital_Exotic`, `Orbital_BulkGoods`, `Orbital_CombatSupplier`, `Orbital_PirateMerchant`. Der imperiale Tributsammler bleibt ausgeschlossen. Bestehende Händlerbestände werden erst beim normalen Sortimentswechsel erneuert. Imperiale Handelsberechtigungen bleiben bestehen.

Die eigenen Trainer verlassen den ungewichteten `ExoticMisc`-Pool und werden aus StockGenerator_Category-Auswahllisten ausgeschlossen. Ihre normale Kategorie `NeurotrainersPsycast` bleibt erhalten. Der eigene Generator erlaubt Kauf und Verkauf; Vanilla-Preise und Vanilla-Trainer werden nicht geändert. Es werden keine Rezepte hinzugefügt. Die kostenlose Fähigkeitswahl und sämtliche bisherigen Fähigkeiten, Stufenpatches und Sprachen bleiben unverändert.

## Prüfung der installierten RimWorld-1.7-Assembly

Geprüft: installierte Version `1.7.5028 rev893`, `RimWorld.app/Contents/MacOS/Assembly-CSharp.dll`, lokal mit ILSpy untersucht. Proprietärer Quelltext und Spiel-DLLs werden nicht ins Repository übernommen.

- `ThingDefGenerator_Neurotrainer.ImpliedThingDefs` erzeugt Items für alle `AbilityDef.IsPsycast`, ohne Levelobergrenze. Die Konstante 6 betrifft nur Vanillas Preisinterpolation. Def-Namen: `Psytrainer_` + `AbilityDef.defName`.
- `DefGenerator.GenerateImpliedDefs_PreResolve` registriert diese Definitionen. Der AP10-Iterator-Postfix setzt nur für `PCL10_`-Psycasts die Preise vor Registrierung/Referenzauflösung; der anschließende Postfix ergänzt Kategorieausschlüsse ohne Duplikate.
- `CompUseEffect_GainAbility.DoEffect` ruft `GainAbility` auf, ohne Level-6-Grenze. `CanBeUsedBy` verlangt Psylink und verhindert doppelt gelernte Fähigkeiten. Bei zu niedrigem Psylink zeigt `ConfirmMessage` eine Warnung: Vorzeitiges Lernen bleibt wie in Vanilla möglich, Nutzung setzt ausreichenden Psylink voraus.
- `Psycast` prüft tatsächliches Psylink-Level. Der vorhandene AP1-Patch erweitert `Pawn_PsychicEntropyTracker.MaxAbilityLevel` von 6 auf 10; vorhandene Stufen/Transzendenz bleiben erhalten.
- `StockGenerator_Category.GenerateThings` benutzt **nicht** `HandlesThingDef`, sondern direkt `excludedThingDefs`. Deshalb ergänzt AP10 diese tatsächliche Ausschlussliste. Tag-Generatoren berücksichtigen die geänderten Tags.
- Alle neun Händler-defNames und ihre stockGenerators wurden gegen die installierten Core-/Royalty-XMLs geprüft.

## Gizmos und Prüfungen

85 PNGs byteidentisch aus `Psycaster-Lvl-10-AP9.zip`, alle 64 × 64, eindeutige Hashes und passende iconPaths. `AP9-Gizmo-SHA256.json` sichert jeden Hash. Der Workflow generiert keine Ersatzbilder mehr; der alte Generator bricht ausdrücklich ab. Historische Grafikplanungen in älteren Dokumenten sind durch diese AP9-Freigabe ersetzt.

`python3 scripts/check_ap10.py` prüft Bilder, Preise, Staffelung, Händler und fehlende Doppeldefinitionen/Rezepte. Bestehende AP2/AP3/AP4/AP5/AP8.8-/Balance-/Metadatenprüfungen bestanden. Historische Balancewarnungen betreffen bestehende Fähigkeiten, nicht die AP10-Handelspreise. XML-Parsing bestanden. Vorherige Defs, Patches und Sprachen wurden mit AP9 byteweise verglichen.

Zusätzlicher lokaler Test mit echten RimWorld-1.7-Typen: zehn Preise, unveränderte Objektidentität, Vanilla-Preis/Tags unverändert, Handelbarkeit, wiederholte Initialisierung ohne Duplikate, Kategorieausschlüsse einschließlich bestehender Ausschlüsse und Installation beider Harmony-Patches. Dies ist ein isolierter Test, kein laufendes Spiel.

## Offene Ingame-Tests

- Start mit Harmony, Royalty, Biotech, VEF und dieser Mod: keine neuen Lade-/Harmony-/Def-Fehler; 85 eindeutige Trainer im Debug-Menü.
- Frische Sortimente aller neun Händler prüfen; mehrere Erneuerungen und insbesondere seltene Level 7–10, imperiale Berechtigungen sowie Kaufen/Verkaufen testen.
- Marktwerte je Level und unveränderte Vanilla-Trainer kontrollieren; Handelsmodifikatoren von Basispreisen unterscheiden.
- Level 7–10 jeweils lernen und einsetzen; zu niedriger Psylink zeigt Warnung/Nutzungssperre, bekannte Fähigkeit wird abgewiesen, Item wird genau einmal verbraucht.
- Kostenloser Aufstieg und ausstehende Wahl bleiben nach Trainerlernen sowie Speichern/Laden erhalten; keine Herstellung verfügbar.
- AP9-Gizmos im Spiel anzeigen; bestehende AP8.8-Tests zu Phasing, Temperaturkugeln, Balance und Modkonflikten bleiben offen.

Keine Workshop-Veröffentlichung oder Änderung installierter Mods/Spielstände. Referenzdateien unverändert.
