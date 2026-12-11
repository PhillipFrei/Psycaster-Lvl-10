# Balanceentscheidungen und offene Punkte – 11.12.2026

**Stand:** Planungsbeschlüsse zur überarbeiteten Datei `Psycaster LEVEL 10.docx`.
**Wichtig:** Die **fünf Streichungen und fünf Levelwechsel** sind seit dem aktuellen Katalogschritt in GitHub-Spieldefinitionen umgesetzt; Gravity Pulse bleibt bei Radius 10 und 60 % Psyfokus. **Level 1–6 sind inzwischen bei allen 56 Psycasts kostenseitig umgesetzt** (Psyfokus, Neuralhitze, explizite Abklingzeit). Die individuellen Kosten-/Hitze-/Abklingzeitkorrekturen für Level 7–10 und die geänderten Effekte (insbesondere Execute, Feuersturm und Transzendente Kausalität) stehen noch aus. Details: [AP8.1 Level-1-Balance](AP8-Balance-Level-1.md), [AP8.2 Level-2-Balance](AP8-Balance-Level-2.md), [AP8.3 Level-3-Balance](AP8-Balance-Level-3.md), [AP8.4 Level-4-Balance](AP8-Balance-Level-4.md), [AP8.5 Level-5-Balance](AP8-Balance-Level-5.md) und [AP8.6 Level-6-Balance](AP8-Balance-Level-6.md). Der Mod-Build enthält **82 aktive Psycasts** und die bisherigen AP6d-Gizmos für diese 82. Siehe [aktueller Katalog](Faehigkeitenkatalog-82.md).

## Allgemeine Kosten- und Abklingzeitregeln

| Level | Psyfokus (%-Punkte) | Neuralhitze |
| ---: | ---: | ---: |
| 1 | 5–10 | 10–20 |
| 2 | 7–14 | 10–20 |
| 3 | 10–18 | 15–25 |
| 4 | 12–24 | 20–30 |
| 5 | 15–30 | 25–40 |
| 6 | 20–45 | 35–50 |
| 7 | 25–50 | 40–65 |
| 8 | 30–60 | 50–75 |
| 9 | 40–70 | 65–90 |
| 10 | 60–80 | 80–100 |

Alle Psycasts: Mindestabklingzeit 1 Spielstunde = 2500 Ticks. Mächtige Effekte dürfen längere Sperren haben. Noch offene individuelle Werte sind nicht entschieden.

**Balancepräferenz:** Psyfokus möglichst im unteren Bereich der jeweiligen Levelspanne. Die neue Neuralhitze-Staffelung ist gegenüber dem vorherigen Vorschlag ungefähr halbiert und auf praktikable Werte gerundet. **Level 1 bleibt bewusst bei den zuvor beschlossenen 10–20 Neuralhitze.** **Level 10 endet bei 80–100.** Dies sind *Kostenkorridore*, für die 56 Psycasts der Level 1–6 umgesetzt; die übrigen 26 Fähigkeiten werden Level für Level angepasst.

**Neuralhitze-Kapazität:** Eine ursprünglich diskutierte Verdoppelung der `PsychicEntropyMax`-Kapazität ist für diesen Vorschlag nicht mehr erforderlich: Die bisherige Größenordnung bei normaler Sensitivität ist etwa 80 auf Psylink 6 und 120 auf Psylink 10; die neuen Obergrenzen von 50 bzw. 100 liegen darunter. Ein bereits gefüllter Hitze-Balken kann den Cast dennoch verhindern. Kapazität und Erholungsrate bleiben vorerst **unverändert**, Spieltests folgen.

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
- **Gravity Pulse Level 8 bleibt**: **10 Felder Radius statt 14**, **60 % Psyfokus statt 62 %**, Neuralhitze derzeit **80** und Cooldown **12 Spielstunden** unverändert. Wirkungsänderung an der Anchor-Definition und Psyfokus in GitHub umgesetzt. Seine aktuellen 80 Neuralhitze liegen **5 über dem neuen Level-8-Korridor von 50–75** und müssen bei der individuellen Hitzeprüfung noch angepasst werden.
- **Transzendente Kausalität Level 10** übernimmt die *Funktion von Gruppen-Schicksalsweben*: Jeder verbündete Pawn im Gebiet verhindert seinen nächsten feindlichen Treffer, nicht nur einen potenziell tödlichen Treffer. Bis zur Einzelentscheidung Radius 8 und Dauer 1 Tag aus der aktuellen Version als naheliegende Bestandswerte notiert, aber nicht zusätzlich ausdrücklich entschieden.

### Änderungen aus `Psycaster LEVEL 10.docx` – Katalogbereinigung umgesetzt

- **Entfernt**: Echo, EmbedPsycast, OrganSkip, HealingBloom (nicht die Level-7-Variante), FateWeavingGroup.
- **Umgesetzt**: BeastBond Level 2 → 6, Extend Level 5 → 6, ExecutionRange Level 9 → 10, Timeshunt Level 4 → 6 und Unmake Level 10 → 7.
- Der aktive Katalog enthält jetzt **82 Psycasts**, verteilt auf Level 1–10: **9/9/10/8/9/11/9/8/6/3**. Die C#-Implementierung und einzelne historische Defs können aus Gründen der Save-Kompatibilität noch unbenutzte frühere Effekte enthalten.

## Verifizierter Stand der beiden offensiven Fähigkeiten

**Gravity Pulse** (aus `PCL10_AP4Abilities.xml`, `PCL10_AP4WorldObjects.xml`, `PCL10_AP4AdvancedCombat.cs`):
- Zielreichweite: 40 Felder.
- Wirkungsradius: **10 Felder** *um den Zielpunkt* (vorher 14).
- 3 Wellen, je 60 Ticks Abstand, je 30 `Crush`-Grundschaden, 180 Ticks Stun.
- Zielbewegung bis 5 Felder näher zum Zentrum pro Welle (Platz erforderlich).
- Sehr hohe armor penetration: `new DamageInfo(def, Props.damage, 10f,...)`.
- **60 % Psyfokus**, derzeit **80 Neuralhitze**, 30.000 Ticks (= 12 Spielstunden) Abklingzeit.
- Die Neuralhitze **80** liegt **5 über dem aktuellen vorgeschlagenen Level-8-Korridor von 50–75**. Die Nutzerentscheidung betraf bislang ausdrücklich nur Radius und Psyfokus; die endgültige Hitzeanpassung ist noch offen.

**Firestorm** (aus `PCL10_AP3Abilities.xml`, `PCL10_AP3Combat.cs`):
- Bisher Radius 8, `Burn`-Schaden 55 gegen feindliche Pawns, zusätzliche Feuer auf etwa 40 % der Zellen im Gebiet.
- Bisher `DamageInfo(..., 0.3f, ...)` = 30 Prozentpunkte Armor Penetration; über `ArmorRating_Heat` abwehrbar.
- Bisher 56 % Psyfokus, 70 Neuralhitze, 10.000 Ticks Abklingzeit; nach dem neuen Level-6-Korridor überschreitet der Psyfokus die Obergrenze von 45 % und die Neuralhitze die Obergrenze von 50.

**Vorgeschlagene, noch nicht bestätigte Firestorm-Einzelwerte (an neuen Kostenrahmen angepasst):**
100 `Burn`-Grundschaden; Radius 8; Rüstungsdurchschlag 10 % statt 30 %, ungefähr 40 % feuererzeugende Zellen; Psyfokus **40 %**, Neuralhitze **45**, Abklingzeit 24 Spielstunden. Diese Zahlen sind ein Diskussionsvorschlag, nicht beschlossen oder im Code umgesetzt. Hitzerüstung bleibt als Gegenmaßnahme erhalten. Das dauerhafte Feuer selbst kann allerdings auch andere Pawns und Gebäude betreffen.

## Technische Trennung der Hitze-Systeme

- **Neuralhitze**: Ressourcenkosten beim Zaubernden, kein Schaden am feindlichen Pawn.
- **ArmorRating_Heat**: Schutz gegen direkten Burn-Schaden nach Rüstungsdurchschlag, Schicht für Schicht.
- **Insulation_Heat**: Schutz gegen hohe Umgebungstemperatur/Hitzschlag, nicht direkt gegen Burn-Angriffe.
- **Burn vs. Flame**: Burn-Direktschaden zündet den Pawn nicht von sich aus an; Firestorm erzeugt separat echte Feuer auf dem Boden.
- **FireShield** aus dieser Mod fängt `DamageDefOf.Burn` vollständig vor dem normalen Schadensdurchlauf ab.

Externe Nachschlagequellen: https://rimworldwiki.com/wiki/Armor_-_Heat , https://rimworldwiki.com/wiki/Insulation_-_Heat .

## Nächste Aufgaben

1. **Level 1–6 (Kosten, Hitze, Abklingzeit): erledigt.** Als nächstes Level 7–10 bei den Kosten festlegen; Effekte/Wirksamkeit separat finalisieren.
2. Balanceausnahmen nicht blind einkürzen: Stattdessen Wirkung, Kosten, Hitze, Cooldown und Level gemeinsam abstimmen.
3. Gameplay-Code: Causality vom tödlichen Treffer auf garantierten ersten Treffer für alle Verbündeten umstellen, einschließlich save/load-sicherer Schutzladungen. Die entfernte Gruppenfähigkeit sauber aus dem Katalog nehmen.
4. **Katalogbereinigung abgeschlossen:** fünf AbilityDefs entfernt und fünf Levelzuordnungen geändert. **Weiter offen:** individuelle Kosten-/Hitze-/Cooldown-Anpassungen, einschließlich Gravity Pulse Neuralhitze 80 auf Level-8-Spanne 50–75.
5. Tests/Generatoren von bisher exakt 87 Icons und Fähigkeiten auf die neue Anzahl **82** umstellen, wenn Katalog fixiert ist; außerdem neue Stilicons je Level generieren.
6. Im echten RimWorld 1.7 prüfen; GitHub-CI ersetzt keine Spieltests.
