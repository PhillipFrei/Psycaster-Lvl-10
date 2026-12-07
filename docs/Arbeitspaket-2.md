# Arbeitspaket 2 – Unterstützung und Versorgung (RimWorld 1.7)

**Stand: 07.12.2026 · Phase:** Quellcode, XML, Übersetzungen und automatisierte Prüfungen in GitHub; **keine RimWorld-Laufzeittests**. Enthält neben AP1 insgesamt **28 AbilityDefs**, davon 24 neu in AP2. Die erste vollständige Veröffentlichung benötigt weiterhin **87 Fähigkeiten** und die Archotech-Splinter-Mechanik.

## Umgesetzte AP2-Fähigkeiten

| Level | Fähigkeit | Implementierte Wirkung |
|---|---|---|
| 1 | Kältekugel | Spawnt sichtbar in geschlossenem Raum; Ziel 16 °C, **180.000 Ticks = 3 Tage**, HeatPush-Regelung. |
| 1 | Wärmekugel | Spawnt sichtbar in geschlossenem Raum; Ziel 24 °C, **3 Tage**, keine Stromkosten. |
| 1 | Hämostase | **Gesamter Blutungsfaktor 0** für 30.000 Ticks = 12 Spielstunden, aber bereits verlorenes Blut wird nicht zurückgegeben. |
| 1 | Healing Boost I | 1,5× natürliche Heilung, 50 % reduzierte Blutung für 12 Stunden. |
| 1 | Brickgate | Steinbrocken in 20 passende Steinblöcke verwandeln; niemals Material duplizieren. |
| 1 | Geschwindigkeit I | 1,25× Bewegung (aus AP1), 12 Stunden. |
| 2 | Guidance | 2× Lernrate (aus AP1), 24 Stunden. |
| 2 | Psychic Calm | Sofort +20 Prozentpunkte zum aktuellen Stimmungsniveau, dazu +20 Stimmungs-Gedanke für 12 Stunden. |
| 2 | Induce Rain | Regenwetter auf der aktuellen Map; 1 Tag Cooldown. |
| 2 | Extinguish | Feuer im Radius 8 löschen, 600 Ticks Cooldown. |
| 2 | Beast Bond | Fremdes oder wildes Tier 24 Stunden kontrollieren, vorherige Fraktion im Hediff speichern und nach Ablauf wiederherstellen. |
| 3 | Geschwindigkeit II | 1,5× Bewegung; Melee/RangedCooldown und AimingDelay ×0,8, 12 Stunden. |
| 3 | Entropic Mend | Bis zu 150 Gegenstands-HP reparieren, Qualitätsstufe bleibt erhalten. |
| 3 | Arbeitseifer I | 1,5× globale Arbeitsgeschwindigkeit (aus AP1), 24 Stunden. |
| 4 | Healing Boost II | 3× Heilungsrate, 2× Immunitätszuwachs, Blutung −70 %, 24 Stunden. |
| 4 | Awaken | Schlaf auf voll setzen; Anesthetic, CatatonicBreakdown, PsychicComa, PsychicShock, BrainShock, CryptosleepSickness, XenogerminationComa entfernen, soweit vorhanden. Andere schwere Erkrankungen bleiben. |
| 4 | Vanometric Charge | Bis zu 5.000 Wd Batterie-Energie oder Mech-Energie-Bedürfnis aufladen. |
| 5 | Arbeitseifer II | 2× globale Arbeitsgeschwindigkeit (aus AP1), 24 Stunden. |
| 5 | Wohnkomfort | Komfort, Erholung, Schlaf +50 Prozentpunkte; dazu +10 Stimmungs-Gedanke für 12 Stunden. |
| 6 | Geschwindigkeit III | **+300 % Bewegung (×4)**; **+150 % Angriffstempo und Zielen (je 2,5×)** durch **0,4× Melee-/RangedCooldown und AimingDelay**; **Terrain-Zusatzkosten −50 %**; **120.000 Ticks = 48 Stunden**. |
| 6 | Deep Regeneration | 4× natürliche Heilungsrate für 48 Stunden, ca. 0,8 Verletzungsschwere alle 600 Ticks, ein schlimmster bleibender Zustand nach 12 Stunden. |
| 6 | Psychic Healing | Schlimmsten heilbaren Zustand über native `HealthUtility.FixWorstHealthCondition` unmittelbar heilen; **80 % Psyfokus**, 100 Neuralhitze. |
| 6 | Healing Bloom | Heilungs-/Immunitätsbonus 3×/2× für verbündete nicht-mechanische Pawns, Radius 7, 24 Stunden. |
| 7 | Healing Bloom – Transzendent | 5× Heilung, 3× Immunität und aktive Zusatzregeneration, Radius 10, 24 Stunden. |
| 7 | Learn | **10.000 Basis-XP**, Auswahl der Fertigkeit durch den Spieler, multipliziert mit Sensitivität des Ziels. 1 Tag Cooldown. |
| 8 | Entropic Focus | +0,0001 Psyfokus/Tick, +0,003 Neuralhitze/Tick; von leer auf voll in 10.000 Ticks = 4 Spielstunden, Abbruch wenn voll. |
| 8 | Vollständige Versorgung | Schlaf, Komfort, Erholung komplett auffüllen; +30 Stimmungs-Gedanke für 24 Stunden. |
| 9 | Große Heilung – Reinigung | Entfernt als negativ markierte Hediffs, Krankheiten und fehlende Körperteile über `RestorePart`; positive Zustände, Psylink und Implantate bleiben erhalten. Abklingzeit 3 Tage. |

## Quell- und Modulstruktur

- `1.7/Source/PCL10_AP2Support.cs` – generische wirksame Support-Effekte, Raumkugeln (gespeichertes Alter), zeitbasierte Regeneration und Speed-III-Terrainkosten-Patch.
- `1.7/Source/PCL10_AP2LearningFocus.cs` – Learn und Entropic Focus.
- `1.7/Source/PCL10_AP2BeastBond.cs` – reversibles Tier-Faktionsband mit Save/Load.
- `1.7/Defs/AbilityDefs/PCL10_AP2*.xml` – 24 neue Psycasts, ergänzend die vier AP1-Prototypen.
- `1.7/Defs/HediffDefs/PCL10_AP2*.xml` – Blutstillung, Heal-Buffs, Tempo, Entropic Focus, Regeneration.
- `1.7/Defs/ThingDefs/PCL10_AP2Orbs.xml` – Orb-Objekte mit 3-Tage-Timer, Temperatur und Leuchten.
- `1.7/Defs/ThoughtDefs/PCL10_AP2Thoughts.xml` – Stimmungs-Gedanken (12 und 24 Stunden).
- `Languages/German/...` – deutsche Fähigkeitennamen und prägnante Beschreibungen; Englisch-Fallback in den AbilityDefs.
- `scripts/check_ap2.py` – prüft 28 eindeutige AbilityDefs, vorhandene Support-Hediffs/-Things/-Thoughts, Nutzerwerte Speed III, Orb-Dauer und Learn-XP.

## Umsetzungshinweise und Grenzen

1. **RimWorld 1.7:** Quellcode gegen `Krafs.Rimworld.Ref 1.7.5028` kompiliert; Laufzeit-XML, Map-/UI-Aktionen und Kompatibilität brauchen weiterhin echten RimWorld-Spieltest.
2. **Temperatur:** Die Orb-Pulse versuchen, den geschlossenen Raum auf 16/24 °C zu regeln; bei sehr großen Räumen oder extremen äußeren Wärmelasten kann die Temperatur vorübergehend abweichen. Nicht mit festen Temperaturanzeigen für jede Größe verwechseln.
3. **Blutstillung:** `totalBleedFactor=0` stoppt weitere Blutungen; bereits verlorenes Blut ist keine Blutungsrate und bleibt unverändert. Neue Verletzungen während der 12 Stunden werden ebenfalls unterdrückt.
4. **Geschwindigkeit:** XML-Statfaktoren `MoveSpeed=4`, `MeleeCooldownFactor=.4`, `RangedCooldownFactor=.4`, `AimingDelayFactor=.4`. Der Harmony-Patch halbiert nur Terrain-`pathCost`, nicht die gesamten Wegkosten. Gegen andere Pathfinding-Mods separat testen.
5. **Geschwindigkeit/Arbeit/Heilung:** Nur eine Stufe desselben Effekt-Typs gleichzeitig; der nächste Cast entfernt ältere Stufen. Bloom und Healing Boost sind unterschiedliche Bonusfamilien.
6. **Heilung:** Deep Regeneration und Reinigung verändern schwere Gesundheitszustände, deshalb besonders mit Biotech, Implantaten, externen Hediffs und Savegames testen.
7. **Beast Bond:** Trotz Speicherung der ursprünglichen Fraktion sind Questtiere, mod-spezifische Tiere und Faction-Change-Hooks gesondert auf Nebenwirkungen zu prüfen.
8. **Learn:** Das Auswahlmenü erscheint nach Verbrauch der Cast-Kosten. Abbruch vergibt keine Erfahrung und erstattet die Cast-Kosten nicht.
9. **VFX und Icons:** Effekte nutzen vorläufige Vanilla-Flecks/Icons; endgültige individuelle Grafiken gehören zu **AP6**.
10. **Noch nicht umgesetzt:** Battle-/Shield-/Fate-Weaving-Psycasts (**AP3**), die restlichen High-Level-Spezialfähigkeiten (**AP4**) und der Archotech Splinter (**AP5**).
11. **Noch nicht in 1.7 getestet:** Erfolg der C#-Kompilierung und Strukturtests ersetzt keinen Test des Mod-Ladevorgangs oder jedes Zaubers im laufenden Spiel. Keine Steam-Workshop-Veröffentlichung vor Gesamtfreigabe.

## Späterer integrativer Spieltest

- [ ] Neuer Spielstand / Save-Load (AP1 Auswahllogik und 7–10).
- [ ] Raumkugeln in 1/100/500-Flächenräumen, offener Raum, Umwandlung von Türen/Raumgrenzen, Neustart nach 2 Tagen.
- [ ] Haemostasis nach schwerer Schussverletzung: tatsächliche Blutung null; nach Ablauf zurück.
- [ ] Speed III: Schussintervalle, Aim-/Warmup-Zeit, MeleeCooldown, Terrain-Differenz auf Schlamm/Boden, Buff nach 48 Stunden weg.
- [ ] Psychische Heilung / Cleanse: Krankheiten, Narben, fehlende Körperteile, Implantate, Psylink, gleichzeitige andere Effekte.
- [ ] Entropic Focus: von leer auf voll, volle Neuralhitze, Cast erneut während schon aktiv.
- [ ] Learn: Skill mit/ohne Sperren, Sensitivität 0/normal/hoch, Auswahl abbrechen.
- [ ] Beast Bond: Wildtiere, Fraktionen, Save-Load, Tod und Ablauf.
- [ ] Strom/Mechs: Batterie aus/in Stromnetz und Biotech optional.
- [ ] Widerstand gegen Drittmod- und Multi-Level-Stacks.

## Quelle

- Nutzerbereitgestellte Referenzen: `Psycast-Referenzmods(1).zip`, `CoolerPsycastsTweaks.zip`, `Archiv.zip`; XML-Definitionen von Sleepy's und Cooler Psycasts sowie vorhandene alte Tweaks.
- [Wünsche, Werte und Beschreibung](Zauberplanung.md) und [AP1-Dokumentation](Arbeitspaket-1.md).

**Status:** AP2 ist als GitHub-Code vorhanden. Es ist noch **keine** vollständige und geprüfte RimWorld-Mod.
