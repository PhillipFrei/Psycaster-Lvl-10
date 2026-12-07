# Arbeitspaket 3 – Kampf und Verteidigung für RimWorld 1.7

**Historischer AP3-Stand; siehe [AP4-Nacharbeiten](Arbeitspaket-4.md) für die inzwischen überarbeiteten Flammenschuss-, Dart-, Chemfuel- und Barriere-Funktionen.**

**Stand: 07.12.2026.** AP3 ergänzt 32 eigene Psycast-Definitionen samt C#-Effekten. Zusammen mit AP1/AP2 sind damit **60 von 87** geplanten Psycasts als Quellcode angelegt. Die C#-Kompilierung und Strukturtests ersetzen **keinen RimWorld-Spieltest**.

## Implementierte AP3-Fähigkeiten

| Level | Fähigkeit | Wirkungsweise im aktuellen Code |
|---|---|---|
| 1 | Fate Weaving | Ein individueller Schutz wehrt den nächsten feindlichen Gewalttreffer innerhalb von 12 Stunden ab. |
| 1 | Ignite | Entzündet das Zielterrain. |
| 1 | Despair | −20 Stimmung für 6 Stunden. |
| 2 | Flammenschuss | 18 Brandschaden und Feuer auf dem Zielfeld. Noch kein animiertes Flugprojektil. |
| 2 | Chemfuelskip | 15 reale Einheiten entzündbarer Chemfuel auf dem Boden, noch keine flüssige Brennzone. |
| 2 | Distortion | Gegner im Radius 7,9 erhalten −50 % Schussgenauigkeit und längere Zielzeit für 12 Stunden. |
| 2 | Trapraise | Bis zu 3 psychische Fallen; 24 Stichschaden bei Gegnerkontakt; halten 2 Tage. |
| 2 | Stun | 180 Ticks Betäubung. |
| 3 | Fire Shield | Brandschaden wird abgefangen, Hitzetoleranz +150 °C für 24 Stunden. |
| 3 | Kinetischer Schild I | Absorbiert 80 Schadenspunkte für höchstens 12 Stunden; Restschaden soll weitergegeben werden. |
| 3 | Frostbite | 30 Frostbite-Schaden oder Cut als Ersatz bei fehlendem DamageDef. |
| 3 | Thermal Shock | 35 Brandschaden. |
| 3 | Mass Burden | Gegner in 5 Feldern Radius um 50 % für 2 Stunden verlangsamen. |
| 3 | Stun Pulse | 180 Ticks Betäubung in Radius 4. |
| 3 | Comfort Shield | Erweitert angenehmen Temperaturbereich um ±50 °C für 24 Stunden. |
| 4 | Fate Weaving – Gruppe | Jeder Verbündete in Radius 6 erhält einen eigenen Ein-Treffer-Schutz. |
| 4 | Dart | 55 Explosionsschaden an feindlichen Pawns in Radius 3; noch kein fallendes Himmelsobjekt. |
| 4 | Rüstungsbruch | 6 Stunden −50 % Rüstung gegen scharf/stumpf/Hitze sowie −20 HP an Kleidung/Rüstung. |
| 4 | Skipscreen | Stationäres Objekt für 12 Stunden, interceptiert hostile Projektile in Radius 6. |
| 4 | Mass Stun | 360 Ticks Betäubung in Radius 8. |
| 4 | Strip | Zwingt einen Gegner, seine getragene Kleidung/Rüstung abzulegen. |
| 5 | Potential Unleashed | Nahkampfschaden +40 %, Angriffstempo +25 %, Tragkraft +50 %, Schmerz halbiert für 6 Stunden; danach Erschöpfung. |
| 5 | Execute | 75 Quetschschaden auf ein nahes Ziel; Rüstung wirkt. |
| 5 | Psychic Feedback | Schaden = 27 × psychische Sensitivität des Ziels (maximal 108). |
| 5 | Jitterskip | Automatischer Ausweich-Skip bei Gewalttreffern, 1,5 % Psyfokusverbrauch je Ausweichaktion. |
| 6 | Firestorm | 55 Brandschaden in Radius 8 und brennende Zellen. |
| 6 | Mass Reflect | Bereits fliegende hostile Projektile in Radius 9 zum ursprünglichen Werfer zurücklenken. |
| 7 | Despair Pulse | −35 Stimmung gegen Feinde in Radius 10 für 6 Stunden. |
| 8 | Psychische Barriere | Blockiert feindliche Angriffs-Psycasts unserer eigenen Mod und psychisch benannte DamageDefs. Fremde Nicht-Schaden-Effekte noch nicht vollständig abgesichert. |
| 8 | Kinetischer Schild II | Absorbiert 400 Schadenspunkte für höchstens 24 Stunden. |
| 9 | Execution – Fernwirkung | 160 Quetschschaden in Reichweite 45; Rüstung wirkt. |
| 9 | Archofeuerstrahl | Strahl entlang einer Linie, bis zu 100 Brandschaden je Pawn/Gebäude, Feuer auf der Bahn. |

## Quellcode und Validierung

- 1.7/Source/PCL10_AP3Combat.cs: Schaden, Stun, Gedanken, Rüstungsbruch, Strip, Fallen, Reflexion, Feuer und Flächeneffekte.
- 1.7/Source/PCL10_AP3Defense.cs: Fate Weaving, begrenzte Schilde, Jitterskip, Schadensinterzeption und Skipscreen.
- 1.7/Defs/AbilityDefs/PCL10_AP3Abilities.xml: 32 neue Level-1–9-AbilityDefs.
- 1.7/Defs/HediffDefs/PCL10_AP3Hediffs.xml: 12 Schutz-, Buff- und Kampfzustände, u. a. Erschöpfung.
- 1.7/Defs/ThingDefs/PCL10_AP3Effects.xml: temporäre Fallen und Skipscreen.
- 1.7/Defs/ThoughtDefs/PCL10_AP3Thoughts.xml: Verzweiflung und Verzweiflungswelle.
- Languages/German/DefInjected/: deutsche Fähigkeitsnamen, Status- und Objekttexte.
- scripts/check_ap3.py: überprüft 32 neue und 60 gesamte Fähigkeitendefinitionen, Effektverweise, Schildwerte und deutsche Übersetzungen.

## Noch offen vor vollständiger Version 1.0

- **Echte RimWorld-1.7-Spieltests**, insbesondere der Harmony-Patch zur Schadensverarbeitung, Save/Load, Schildverbrauch, Friendly Fire, Mood-/Armor-Statwirkung, Projektilmanipulation, Feuer und KI.
- Kampf-Effekte präzisieren: Flammenschuss noch ohne animiertes Geschoss, Dart ohne Skyfaller, Distortion als einmaliger Bereichs-Debuff statt dauerhafter Emitter, Chemfuelskip als Gegenstandsstapel statt Brandpfütze.
- Fire Shield schützt derzeit vor Brandschaden, aber die Verhinderung jeder Entzündung ist noch nicht nachgewiesen.
- Psychische Barriere blockiert unsere eigenen feindlichen Casts und psychisch markierten Schaden; Third-Party-Compatibility folgt später.
- Combat Extended und andere Kampfmods können Projectile-/Armor-Hooks verändern; derzeit **keine nachgewiesene CE-Kompatibilität**.
- 27 weitere Psycasts fehlen (AP4), außerdem Archotech Splinter (AP5), endgültige Icons/VFX (AP6) und der Gesamtintegrationstest (AP7).

## Testmatrix für AP7

- Fate Weaving solo und Gruppe: feindlicher Treffer, Friendly Fire, unterschiedliche Schäden, Save/Load.
- Schildkapazitäten 80 und 400: volle, halbe, überschießende Treffer; korrekte Schadensreste.
- Jitterskip mit und ohne freien Platz und mit leerem Psyfokus.
- Feuer-/Kälteschaden, Rüstung, Betäubung und Mechs.
- Fallen: Besitzer, Feinderkennung, Auflösung nach Auslösung oder 2 Tagen.
- Skipscreen und Mass Reflect im laufenden Projektilflug, einschließlich Mörsern.
- Strip und Rüstungsbruch an fremder/questkritischer Ausrüstung.
- Buffs, Gedanken, Cooldowns und Zielauswahl bei mehreren Pawns.

**Quellen:** docs/Zauberplanung.md, docs/Importierte-Anpassungen.md, Nutzerarchiv Psycast-Referenzmods(1).zip (Fate-Weaving-Referenz und Cooler-Psycasts-Quellen). Keine fremden Workshop-DLLs als Teil der neuen Mod übernommen.
