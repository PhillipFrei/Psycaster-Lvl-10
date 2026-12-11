# Balanceprüfung – Iststand gegen neue Kostenregeln (11.12.2026)

> **Historische Momentaufnahme.** Diese Prüfung bezieht sich auf frühere Kostenkorridore. Die inzwischen vereinbarten aktuellen Bereiche stehen in [Balancebeschluesse-2026-12-11.md](Balancebeschluesse-2026-12-11.md): Level 1 = 10–20 Neuralhitze, Level 10 = 80–100; die früher gezählten Regelabweichungen (58/87) sind **nicht mehr die aktuelle Abweichungszahl**. Eine neue vollständige Einzelwertprüfung folgt nach der Katalogbereinigung.

**Status: Analyse und Änderungskandidaten, noch keine Balancing-Änderung im Code.**
Grundlage: die sechs XML-Dateien unter `1.7/Defs/AbilityDefs/` (Stand GitHub `main` vom 11.12.2026), relevante Hediff-/C#-Mechaniken sowie die vom Benutzer überarbeitete Dokumentation `Psycaster LEVEL 10.docx`.

## Vereinbarte Richtwerte

| Psylink | Psyfokus in Prozentpunkten | Neuralhitze |
|---:|---:|---:|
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

**Jeder Psycast erhält mindestens eine Spielstunde (= 2500 Ticks) Abklingzeit**. Bereits stärkere Fähigkeiten dürfen längere Abklingzeiten erhalten.

## Prüfung des aktuellen 87-Ability-Codes

**58/87** Abilities verletzen mindestens eine Vorgabe. Die Kategorien überlappen:
**32** außerhalb der Psyfokuskosten, **38** außerhalb der Neuralhitze, **25** ohne explizite Abklingzeit bzw. mit unter 2500 Ticks (davon 16 ohne expliziten Eintrag, 9 unter 2500).

| Level | Bestand | Psyfokus abweichend | Hitze abweichend | Abklingzeit abweichend | Mind. ein Verstoß |
|---:|---:|---:|---:|---:|---:|
| 1 | 9 | 2 | 7 | 7 | 9 |
| 2 | 10 | 6 | 4 | 6 | 10 |
| 3 | 10 | 1 | 3 | 8 | 8 |
| 4 | 10 | 2 | 6 | 1 | 7 |
| 5 | 12 | 4 | 5 | 2 | 5 |
| 6 | 10 | 4 | 4 | 0 | 5 |
| 7 | 8 | 2 | 3 | 0 | 3 |
| 8 | 8 | 2 | 1 | 1 | 2 |
| 9 | 7 | 6 | 4 | 0 | 6 |
| 10 | 3 | 3 | 1 | 0 | 3 |

### Vollständige Liste der Psyfokus-Ausreißer (Istkosten in %)

- **L1:** Ignite (4), SpeedI (4).
- **L2:** BeastBond (20), Distortion (16), Extinguish (6), InduceRain (18), Stun (7), Trapraise (16).
- **L3:** WorkFocusI (9).
- **L4:** FateWeavingGroup (35), Skipscreen (33).
- **L5:** Extend (19), Jitterskip (24), Phase (18), WorkFocusII (16).
- **L6:** FertilitySkip (27), Firestorm (56), HealingBloom (55), PsychicHealing (80).
- **L7:** HealingBloomAscended (70), SkillDrain (22).
- **L8:** EntropicFocus (0), PsychicBarrier (38).
- **L9:** Annihilate (76), ArchofireBeam (80), ExecutionRange (75), PurgeBad (90), Resurrect (95), ReverseTime (80).
- **L10:** ArchotechCataclysm (96), TranscendentCausality (85), Unmake (55).

### Schwerwiegende Neuralhitze-Abweichungen

- L6: PsychicHealing 100 statt maximal 60, Firestorm 70 statt maximal 60, SpeedIII 70 statt 60.
- L7: HealingBloomAscended 80 statt maximal 70.
- L9: PurgeBad 105, Resurrect 110, ReverseTime 100 statt maximal 90; ArchofireBeam 95 statt 90.
- L10: ArchotechCataclysm 120 statt maximal 100.
- L8: EntropicFocus hat ausdrücklich 0 als Sofortkosten; die während der Wirkung generierte Neuralhitze ist gesondert zu prüfen.

### Stärkebalance-Kandidaten vor automatischer Preisänderung

| Kandidat | Grund | Prüfrichtung |
|---|---|---|
| FateWeavingGroup L4 | Ein vermiedener Treffer **für jeden** Verbündeten vs. L10 TranscendentCausality nur tödliche Treffer | L4 abschwächen/verschieben oder L10 klar aufwerten |
| Timeshunt L4 | Ein Gegner wird sechs Stunden aus dem Kampf entfernt | Levelzuordnung |
| Skipscreen L4 | Stationäre Projektilabwehr Radius 6 für zwölf Stunden | Levelzuordnung/Dauer |
| FireShield L3 | Volle Blockade von Brandschaden für 24 Stunden | Levelzuordnung/Dauer |
| Trapraise L2 | Drei Fallen zu je 24 Schaden bleiben zwei Tage | Level/Schaden |
| Guidance L2 | +100 % Lernrate für alle Fertigkeiten 24 Stunden | Level/Boost/Dauer |
| Execute L5 | Neue DOCX fordert sofortigen Tod, Code verursacht nur 75 Quetschschaden | Wenn Soforttod: höheres Level und lange Abklingzeit |
| PotentialUnleashed L5 | Neue DOCX erhöht den Buff deutlich gegenüber aktuellem Code | Gegen SpeedIII/andere Buffs abgleichen |
| Phase L5 | Neue DOCX verspricht 12 Stunden Wanddurchquerung, Code nur einmaligen Skip | Funktion und Einstufung klären |
| SpeedIII L6 | Aktuell ×4 Bewegung, Angriffstempo bis ×2.5, zwei Tage; neue DOCX 250 %/175 %, ein Tag | Reduzieren an neue Beschreibung |
| Firestorm L6 | Neue DOCX verlangt 100 Flammenschaden AoE, Code nur 55 | Nicht ohne Levelvergleich erhöhen |
| PsychicHealing L6 | Sofort schwere Erkrankung/Verletzung heilen, aktuell 80 %/100 Hitze | Wirkung, Level oder Kosten abgleichen |
| DespairPulse L7 | Nur -35 Stimmung im Gebiet gegenüber L1 -20 an einem Ziel | Evtl. zu schwach für Level 7 |
| Learn L7 | Sofort 10.000 Basis-XP × Sensitivität | Wiederholbarkeit/Power prüfen |
| GravityPulse L8 | Radius 14, drei Schadensimpulse à 30, Betäubung | Sehr stark gegenüber L9-Angriffen |
| ReverseTime L9 | Entfernt ausdrücklich auch Implantate, Psylink und Mechlink | Risiko/Nutzen prüfen |
| TranscendentCausality L10 | Verhindert nur tödlichen Treffer, Gruppenfassung L4 verhindert beliebigen Treffer | L10-Mehrwert sichern |
| Unmake L10 | Materialrückgewinnung nach sieben Tagen Abklingzeit | Eventuell zu schwach / anderes Level |

## Bereits angekündigte Inhaltsänderungen (noch nicht in GitHub übernommen)

- Echo, EmbedPsycast, OrganSkip und HealingBloom (L6) entfallen laut Dokument.
- BeastBond von L2 nach L6, Extend von L5 nach L6, ExecutionRange von L9 nach L10.
- FateWeaving bleibt laut jüngster Entscheidung L1 mit **genau einem** verhinderten Treffer (die zuvor notierte Drei-Treffer-Variante ist überholt).
- Aus den genannten vier Streichungen würden **83 statt 87** aktive Casts.
- FertilitySkip soll laut Dokument 5×5 Pflanzenwuchs über 12 Stunden ×10 sein, der aktuelle Code beeinflusst dagegen einen Pawn: Funktionsänderung erforderlich.

## Vorgehen für spätere Umsetzung

1. Streichungen und Levelwechsel endgültig im Fähigkeitenkatalog berücksichtigen.
2. Pro Level Effektstärke/-dauer einschließlich Heilung, Schaden, Schutz beurteilen.
3. Dann konkrete Psyfokus-/Hitze-Kosten pro Fähigkeit im jeweiligen Korridor festlegen.
4. Überall eine explizite Abklingzeit ≥ 2500 Ticks setzen; stärkere Casts länger sperren.
5. Ausnahme `EntropicFocus` gesondert behandeln: Ein Fokus-**Aufladecast** lässt sich nicht sinnvoll mit hohen **Start-Fokuskosten** bepreisen, wenn er bei leerem Psyfokus funktionieren soll.
6. Funktionen, Lokalisierungen, Build-Checks, Icon-Zuordnung und tatsächliche Spieltests aktualisieren.

Ein erfolgreicher GitHub-CI-Build ersetzt den RimWorld-Ingame-Test nicht.
