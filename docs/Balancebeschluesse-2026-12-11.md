# Balanceentscheidungen und offene Punkte – 11.12.2026

**Stand:** Planungsbeschlüsse zur überarbeiteten Datei `Psycaster LEVEL 10.docx`.
**Wichtig:** Beschlüsse sind *noch nicht* in den spielbaren AbilityDefs/HediffDefs/C#-Mechaniken umgesetzt. Der aktuelle Mod-Build enthält noch 87 Fähigkeiten und AP6d-Gizmos.

## Allgemeine Kosten- und Abklingzeitregeln

| Level | Psyfokus (%-Punkte) | Neuralhitze |
| ---: | ---: | ---: |
| 1 | 5–10 | 10–20 |
| 2 | 8–15 | 15–25 |
| 3 | 12–22 | 20–35 |
| 4 | 18–30 | 25–40 |
| 5 | 25–40 | 30–50 |
| 6 | 30–50 | 35–60 |
| 7 | 35–55 | 40–70 |
| 8 | 40–65 | 45–80 |
| 9 | 50–70 | 55–90 |
| 10 | 60–80 | 65–100 |

Alle Psycasts: Mindestabklingzeit 1 Spielstunde = 2500 Ticks. Mächtige Effekte dürfen längere Sperren haben. Noch offene individuelle Werte sind nicht entschieden.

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
- **Gravity Pulse Level 8 bleibt**, Radius zunächst unverändert 14 Felder; über Abklingzeit lässt sich ggf. feinjustieren.
- **Transzendente Kausalität Level 10** übernimmt die *Funktion von Gruppen-Schicksalsweben*: Jeder verbündete Pawn im Gebiet verhindert seinen nächsten feindlichen Treffer, nicht nur einen potenziell tödlichen Treffer. Bis zur Einzelentscheidung Radius 8 und Dauer 1 Tag aus der aktuellen Version als naheliegende Bestandswerte notiert, aber nicht zusätzlich ausdrücklich entschieden.

### Bereits aus `Psycaster LEVEL 10.docx` vorgemerkte Änderungen

- **Entfernen**: Echo, EmbedPsycast, OrganSkip, HealingBloom (nicht die Level-7-Variante).
- **Levelwechsel**: BeastBond Level 2 → 6, Extend Level 5 → 6, ExecutionRange Level 9 → 10.
- Nach allen fünf vorgesehenen Streichungen wäre der Katalog bei **82 aktiven Casts**. Es sind dann voraussichtlich 9/9/10/8/9/11/9/8/6/3 Casts über die Level 1 bis 10 verteilt. Diese Zählung betrifft nur den Zielkatalog, nicht den aktuellen GitHub-Code.

## Verifizierter Stand der beiden offensiven Fähigkeiten

**Gravity Pulse** (aus `PCL10_AP4Abilities.xml`, `PCL10_AP4WorldObjects.xml`, `PCL10_AP4AdvancedCombat.cs`):
- Zielreichweite: 40 Felder.
- Wirkungsradius: 14 Felder *um den Zielpunkt*.
- 3 Wellen, je 60 Ticks Abstand, je 30 `Crush`-Grundschaden, 180 Ticks Stun.
- Zielbewegung bis 5 Felder näher zum Zentrum pro Welle (Platz erforderlich).
- Sehr hohe armor penetration: `new DamageInfo(def, Props.damage, 10f,...)`.
- 62 % Psyfokus, 80 Neuralhitze, 30.000 Ticks (= 12 Spielstunden) Abklingzeit.
- Obergrenzen der 8. Stufe eingehalten (40–65 %, 45–80).

**Firestorm** (aus `PCL10_AP3Abilities.xml`, `PCL10_AP3Combat.cs`):
- Bisher Radius 8, `Burn`-Schaden 55 gegen feindliche Pawns, zusätzliche Feuer auf etwa 40 % der Zellen im Gebiet.
- Bisher `DamageInfo(..., 0.3f, ...)` = 30 Prozentpunkte Armor Penetration; über `ArmorRating_Heat` abwehrbar.
- Bisher 56 % Psyfokus, 70 Neuralhitze, 10.000 Ticks Abklingzeit; beide Kosten überschreiten Level-6-Bereiche.

**Vorgeschlagene, noch nicht bestätigte Firestorm-Einzelwerte:**
100 `Burn`-Grundschaden; Radius 8; Rüstungsdurchschlag 10 % statt 30 %, ungefähr 40 % feuererzeugende Zellen; Psyfokus 50 %, Neuralhitze 60, Abklingzeit 24 Spielstunden. Hitzerüstung bleibt als Gegenmaßnahme erhalten. Das dauerhafte Feuer selbst kann allerdings auch andere Pawns und Gebäude betreffen.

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
