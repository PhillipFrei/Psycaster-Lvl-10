# Balanceentscheidungen und offene Punkte – 11.12.2026

**Stand:** Planungsbeschlüsse zur überarbeiteten Datei `Psycaster LEVEL 10.docx`.
**Wichtig:** Bis auf Gravity Pulse (Radius 10, 60 % Psyfokus) sind die Balancebeschlüsse *noch nicht* in den spielbaren AbilityDefs/HediffDefs/C#-Mechaniken umgesetzt. Der aktuelle Mod-Build enthält weiterhin 87 Fähigkeiten und AP6d-Gizmos.

## Allgemeine Kosten- und Abklingzeitregeln

| Level | Psyfokus (%-Punkte) | Neuralhitze |
| ---: | ---: | ---: |
| 1 | 5–10 | 10–20 |
| 2 | 7–14 | 15–30 |
| 3 | 10–18 | 25–45 |
| 4 | 12–24 | 35–60 |
| 5 | 15–30 | 50–80 |
| 6 | 20–45 | 65–100 |
| 7 | 25–50 | 80–125 |
| 8 | 30–60 | 100–150 |
| 9 | 40–70 | 125–175 |
| 10 | 60–80 | 150–200 |

Alle Psycasts: Mindestabklingzeit 1 Spielstunde = 2500 Ticks. Mächtige Effekte dürfen längere Sperren haben. Noch offene individuelle Werte sind nicht entschieden.

**Neue Balancepräferenz:** Die einzelnen Psycasts werden im Regelfall im **unteren Bereich des Psyfokus-Korridors** bepreist. Die höhere Neuralhitze der höheren Level ist ausdrücklich gewünscht. Die Tabelle ist die **neue vorgeschlagene** Staffelung: Level 6 reicht ungefähr bis 100 Hitze, Level 10 ungefähr bis 200.

**Technisch zwingend zu berücksichtigen:** Die bisherige Neuralhitze-Kapazität eines Pawns mit 100 % psychischer Sensitivität beträgt etwa 80 bei Psylink 6 und 120 bei Psylink 10 (mit den aktuellen Mod-Stufen 7–10). Ohne passende Erhöhung des `PsychicEntropyMax` würden 100 Hitze auf Level 6 bzw. 200 auf Level 10 bei normalem Heat-Limit die Fähigkeit nicht regulär erlauben. Die Kapazitäts-Skalierung und ggf. Hitzeerholungsrate müssen **vor Umsetzung der hohen Einzelwerte** separat festgelegt und im Spiel geprüft werden. Keine automatische Anhebung der Kapazität ohne explizite Entscheidung.

## Festgehaltene Beschlüsse

- **Fate Weaving / Schicksalsweben bleibt Level 1** und verhindert genau einen feindlichen Treffer (höchstens 12 Spielstunden).
- **Guidance Level 2 bleibt**, bestehende Wirkung bleibt.
- **Trapraise Level 2 bleibt**, bestehende Wirkung bleibt.
- **Fire Shield / Feuerschild Level 3 bleibt**, bestehende Wirkung bleibt.
- **Skipscreen Level 4 bleibt**, bestehende Wirkung bleibt. Das gesprochene „Skips Greed“ wird im Kontext als „Skipscreen“ verstanden.
- **Timeshunt wandert Level 4 → Level 6**; die derzeitige sechs Spielstunden lange Entfernung eines Gegners vom Kampf ist für Level 4 zu stark.
- **Fate Weaving – Gruppe (Level 4) entfällt** vollständig.
- **Execute bleibt Level 5**, soll eine *sehr lange Abklingzeit* erhalten. In der User-DOCX sind 15 Spieltage und Nahkampf angegeben; die mündliche Einschränkung nach „soll aber nur …“ ist unvollständig, darum keine zusätzliche Einschränkung erfinden.
- **Feuersturm Level 6 bleibt** und soll sehr hohen echten `Burn`-Schaden mit Hitzerüstung als Konter verursachen, zusätzlich zu tatsächlichen Bränden.
- **Verzweiflungswelle Level 7 bleibt**.
- **Unmake wandert Level 10 → Level 7**.
- **Gravity Pulse Level 8 bleibt**: **10 Felder Radius statt 14**, **60 % Psyfokus statt 62 %**, Neuralhitze derzeit **80** und Cooldown **12 Spielstunden** unverändert. Wirkungsänderung an der Anchor-Definition und Psyfokus in GitHub umgesetzt. Der 8er-Hitzewert wird erst im Rahmen der neuen Hitze-/Kapazitäts-Balance geprüft.
- **Transzendente Kausalität Level 10** übernimmt die *Funktion von Gruppen-Schicksalsweben*: Jeder verbündete Pawn im Gebiet verhindert seinen nächsten feindlichen Treffer, nicht nur einen potenziell tödlichen Treffer. Bis zur Einzelentscheidung Radius 8 und Dauer 1 Tag aus der aktuellen Version als naheliegende Bestandswerte notiert, aber nicht zusätzlich ausdrücklich entschieden.

### Bereits aus `Psycaster LEVEL 10.docx` vorgemerkte Änderungen

- **Entfernen**: Echo, EmbedPsycast, OrganSkip, HealingBloom (nicht die Level-7-Variante).
- **Levelwechsel**: BeastBond Level 2 → 6, Extend Level 5 → 6, ExecutionRange Level 9 → 10.
- Nach allen fünf vorgesehenen Streichungen wäre der Katalog bei **82 aktiven Casts**. Es sind dann voraussichtlich 9/9/10/8/9/11/9/8/6/3 Casts über die Level 1 bis 10 verteilt. Diese Zählung betrifft nur den Zielkatalog, nicht den aktuellen GitHub-Code.

## Verifizierter Stand der beiden offensiven Fähigkeiten

**Gravity Pulse** (aus `PCL10_AP4Abilities.xml`, `PCL10_AP4WorldObjects.xml`, `PCL10_AP4AdvancedCombat.cs`):
- Zielreichweite: 40 Felder.
- Wirkungsradius: **10 Felder** *um den Zielpunkt* (vorher 14).
- 3 Wellen, je 60 Ticks Abstand, je 30 `Crush`-Grundschaden, 180 Ticks Stun.
- Zielbewegung bis 5 Felder näher zum Zentrum pro Welle (Platz erforderlich).
- Sehr hohe armor penetration: `new DamageInfo(def, Props.damage, 10f,...)`.
- **60 % Psyfokus**, derzeit **80 Neuralhitze**, 30.000 Ticks (= 12 Spielstunden) Abklingzeit.
- Die Neuralhitze liegt unter dem *vorgeschlagenen neuen* Level-8-Korridor von 100–150 und wird nach Anpassung der Kapazität gesondert behandelt.

**Firestorm** (aus `PCL10_AP3Abilities.xml`, `PCL10_AP3Combat.cs`):
- Bisher Radius 8, `Burn`-Schaden 55 gegen feindliche Pawns, zusätzliche Feuer auf etwa 40 % der Zellen im Gebiet.
- Bisher `DamageInfo(..., 0.3f, ...)` = 30 Prozentpunkte Armor Penetration; über `ArmorRating_Heat` abwehrbar.
- Bisher 56 % Psyfokus, 70 Neuralhitze, 10.000 Ticks Abklingzeit; nach dem neuen Level-6-Korridor überschreitet der Psyfokus die Obergrenze von 45 %, die Hitze liegt innerhalb 65–100.

**Vorgeschlagene, noch nicht bestätigte Firestorm-Einzelwerte (an neuen Kostenrahmen angepasst):**
100 `Burn`-Grundschaden; Radius 8; Rüstungsdurchschlag 10 % statt 30 %, ungefähr 40 % feuererzeugende Zellen; Psyfokus **40 %**, Neuralhitze **90**, Abklingzeit 24 Spielstunden. Diese Zahlen sind ein Diskussionsvorschlag, nicht beschlossen oder im Code umgesetzt. Hitzerüstung bleibt als Gegenmaßnahme erhalten. Das dauerhafte Feuer selbst kann allerdings auch andere Pawns und Gebäude betreffen.

## Technische Trennung der Hitze-Systeme

- **Neuralhitze**: Ressourcenkosten beim Zaubernden, kein Schaden am feindlichen Pawn.
- **ArmorRating_Heat**: Schutz gegen direkten Burn-Schaden nach Rüstungsdurchschlag, Schicht für Schicht.
- **Insulation_Heat**: Schutz gegen hohe Umgebungstemperatur/Hitzschlag, nicht direkt gegen Burn-Angriffe.
- **Burn vs. Flame**: Burn-Direktschaden zündet den Pawn nicht von sich aus an; Firestorm erzeugt separat echte Feuer auf dem Boden.
- **FireShield** aus dieser Mod fängt `DamageDefOf.Burn` vollständig vor dem normalen Schadensdurchlauf ab.

Externe Nachschlagequellen: https://rimworldwiki.com/wiki/Armor_-_Heat , https://rimworldwiki.com/wiki/Insulation_-_Heat .

## Nächste Aufgaben

1. Die konkreten Wirkungs- und Kostenwerte levelweise finalisieren.
2. Balanceausnahmen nicht blind einkürzen: Stattdessen Wirkung, Kosten, Hitze, Cooldown und Level gemeinsam abstimmen.
3. Gameplay-Code: Causality vom tödlichen Treffer auf garantierten ersten Treffer für alle Verbündeten umstellen, einschließlich save/load-sicherer Schutzladungen. Die entfernte Gruppenfähigkeit sauber aus dem Katalog nehmen.
4. Timeshunt/Unmake und vorherige Levelwechsel, Entfernen, Kostenschwellen umsetzen.
5. Tests/Generatoren von bisher exakt 87 Icons und Fähigkeiten auf die neue Anzahl **82** umstellen, wenn Katalog fixiert ist; außerdem neue Stilicons je Level generieren.
6. Im echten RimWorld 1.7 prüfen; GitHub-CI ersetzt keine Spieltests.
