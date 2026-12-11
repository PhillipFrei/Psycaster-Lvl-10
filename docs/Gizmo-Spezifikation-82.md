# Verbindliche Gizmo-Spezifikation für 85 aktive Psycasts

**Stand: 11.12.2026 · RimWorld 1.7 · Freigabe für Planung, nicht für die Bildmotive.**

Die `AbilityDef`-Einträge in `1.7/Defs/AbilityDefs/` und die aktuelle
Datei [Faehigkeitenkatalog-82.md](Faehigkeitenkatalog-82.md) sind die
einzigen maßgeblichen Quellen für aktive Fähigkeiten und Level.
`Zauberplanung.md`, AP6a–AP6d und die handgemalten 87er-Bildtafeln sind
historische Referenzen. Bei Widersprüchen gilt der 85er-Katalog.
Die deutschen Bezeichnungen sind verbindliche Anzeigetexte; englische
Übersetzungen folgen später, technische `defName`-IDs bleiben bestehen.

## 1. Verbindliche Level-Farbpalette

Die Rahmenfarben werden **außerhalb** des gemalten Motivs hinzugefügt;
der Illustrationsstil bleibt unverändert. Ein Level erhält **immer**
dieselbe Farbe. Bisherige handgemalte Entwurfskacheln werden im aktuellen
Arbeitsschritt **nicht neu gezeichnet, eingefärbt oder generiert**.

| Level | Name | RGB / Hex | Anzahl aktiv |
|---:|---|---|---:|
| 1 | Türkis | `#51C5DD` | 9 |
| 2 | Blau | `#469BEE` | 9 |
| 3 | Indigo | `#5D69D7` | 10 |
| 4 | Lavendel | `#8E80E8` | 10 |
| 5 | Flieder | `#B386F1` | 9 |
| 6 | Violett | `#A663D9` | 9 |
| 7 | Magenta | `#CE58C1` | 9 |
| 8 | Rosé | `#E87C96` | 8 |
| 9 | Rot | `#EC5260` | 7 |
| 10 | Hellgold | `#F9E1A4` | 5 |
| **Summe** | | | **85** |

Verlauf: **Türkis → Blau → Indigo → Lavendel → Flieder → Violett → Magenta
→ Rosé → Rot → Hellgold**. Level 3 ist ausdrücklich Indigo unmittelbar
nach Blau; Grün entfällt vollständig. Von Indigo über Lavendel und Flieder
führt der Verlauf über Violett, Magenta und Rosé bis Rot.

Die technische Farbdefinition für die bisherigen, algorithmisch gezeichneten
Provisorien ist `scripts/generate_gizmos.py::LEVEL_COLORS`. Die neuen
handgemalten Motive werden separat nach den gleichen Farben gerahmt.

## 2. Abgleich der alten 87 Kacheln gegen 85 aktive Fähigkeiten

Die Sammlung `Psycaster_87_Handgemalte_Gizmos_Entwurfskacheln.zip`
enthält 87 historische Kacheln. Es werden nur die 85 aktiven Einträge
weitergeführt. Die alten Einzelbilder dürfen vorerst als **unveränderte
Quellreferenz** archiviert werden; das Entfernen eines Eintrags aus der
aktiven Liste ist kein Auftrag, Bilddateien dauerhaft zu löschen.

### Streichen (kein aktiver `AbilityDef`-Eintrag mehr)

| Ehemaliges Level | DefName | Alter Entwurf |
|---:|---|---|
| 4 | `PCL10_FateWeavingGroup` | Gruppenschicksalsweben |
| 5 | `PCL10_Echo` | Echo |
| 5 | `PCL10_EmbedPsycast` | Psycast einbetten |
| 6 | `PCL10_OrganSkip` | Organskip |
| 6 | `PCL10_HealingBloom` | Heilungsblüte |

Die transzendente Heilungsblüte `PCL10_HealingBloomAscended` bleibt
erhalten.

### Nur verschieben (gleiche technische ID, gleiches bisheriges Quellbild)

| Fähigkeit | Bisher | Aktuell |
|---|---:|---:|
| Tierbindung / `PCL10_BeastBond` | 2 | 6 |
| Zeitversatz / `PCL10_Timeshunt` | 4 | 9 |
| Reichweite erweitern / `PCL10_Extend` | 5 | 6 |
| Auflösen / `PCL10_Unmake` | 10 | 7 |
| Fernhinrichtung / `PCL10_ExecutionRange` | 9 | 10 |

Neue Levelmengen: **9 / 9 / 10 / 8 / 9 / 11 / 9 / 8 / 6 / 3**.
Es gibt für **jede** aktive Fähigkeit einen historischen Kachel-Eintrag,
aber **nicht** für jede ein qualitativ oder inhaltlich freigegebenes Motiv.

## 3. Deutschsprachige Anzeigenamen

Die Labels in `Languages/German/DefInjected/AbilityDef/` sind die
verbindliche Quelle. Bereinigte Misch-/Englischnamen:

- `PCL10_FateWeaving` → **Schicksalsweben**
- `PCL10_Chemfuelskip` → **Treibstoff beschwören**
- `PCL10_Guidance` → **Lernhilfe**
- `PCL10_Skipscreen` → **Skip-Schirm**
- `PCL10_Jitterskip` → **Zitterskip**

Die technischen IDs bleiben absichtlich auf Englisch.

## 4. Konkrete Liste für spätere Neuzeichnung

**Diese 13 Motive sind nicht freigegeben** (gemäß aktuellem
Soll-Ist-Abgleich der 87er-Entwurfstafeln):

| ID | Angezeigter Name | Level | Erforderliches Motiv |
|---|---|---:|---|
| `PCL10_Brickgate` | Steinblöcke | 1 | 1 Felsbrocken wird in passende Ziegel verwandelt |
| `PCL10_EntropicMend` | Entropische Reparatur | 3 | beschädigter Gegenstand/Schutzkleidung wird repariert, nicht ein Mensch |
| `PCL10_ComfortShield` | Temperaturschild | 3 | Schutz vor Feuer **und** Kälte statt Komfort/Bett |
| `PCL10_Dart` | Weltraumschrott-Einschlag | 4 | herabfallender orbitaler Schrott, kein Psi-Pfeil |
| `PCL10_FertilitySkip` | Fruchtbarkeits-Skip | 6 | Fruchtbarkeitswirkung auf Pawn, nicht Pflanzenwachstum |
| `PCL10_Graftskip` | Verletzungstransfer | 7 | Wunde wandert von Verbündetem zu Gegner |
| `PCL10_SkillDrain` | Kampffertigkeit entziehen | 7 | Shooting/Melee-Kampffertigkeit wird psychisch entzogen |
| `PCL10_Entomb` | Einschließen | 7 | eingemauerter Pawn, nicht Durchqueren einer Wand |
| `PCL10_ReverseGravity` | Umgekehrte Gravitation | 8 | angehobene und fallende Gegner |
| `PCL10_Multicast` | Mehrfachzauber | 8 | ein Zauber trifft mehrere Gegner |
| `PCL10_FullSupply` | Vollständige Versorgung | 8 | Ruhe/Erholung/Komfort werden aufgefüllt, keine Rohstoffe |
| `PCL10_Annihilate` | Vernichtung | 9 | feindliche Strukturen zerfallen, Gelände wird unpassierbar |
| `PCL10_ArchofireBeam` | Archofeuerstrahl | 9 | breiter durchgehender Feuerstrahl, kein einzelner Pfeil |

Außerdem als **Ähnlichkeitsverdacht zu prüfen**, jedoch nicht pauschal
als pixelidentisch zu behaupten:
Lernhilfe/Lernen, Phase/Einschließen, Perfekter Skip/Portal,
Weltraumschrott-Einschlag/Gammastrahl/Archofeuerstrahl und
Hinrichtung/Fernhinrichtung. Die bereits gestrichenen Doppelungen
werden nicht neu generiert.

## 5. Strenger, überprüfbarer Arbeitsablauf

1. Vor dem Zeichnen die aktuelle Liste aus den `AbilityDef`-Dateien laden,
   nicht aus alten Bildübersichten oder frei generierten Beschriftungen.
2. Exakt **eine** aktive Fähigkeit pro Bildgenerierung; deutsches Label
   wird erst nachträglich aus der DefInjected-Lokalisierung ergänzt.
3. Ohne neue Freigabe **keine Neuzeichnung** der als korrekt
   vermerkten Motive; fehlerhafte Motive in einer expliziten Prüfliste führen.
4. Normierte Rahmen nach Levelpalette; reale Darstellung bei 64×64,
   48×48 und 32×32 kontrollieren.
5. Levelübersicht programmatisch aus 85er-Katalog und freigegebenen
   Einzelbildern zusammensetzen, nie generative Beschriftungen.
6. Bei jeder Publikation überprüfen: 85 IDs, 85 Bildzuordnungen, keine
   Dubletten von IDs, kein Bild einer gestrichenen Fähigkeit,
   korrekte Levelverteilung, Farbschema und deutsche Texte.
7. Keine lokalen referenzierten RimWorld-/Workshop-Dateien verändern.
   GitHub ist der maßgebliche Ort für Quellcode, Dokumentation und Builds.

## 6. Aktueller Bearbeitungsstatus

**Jetzt umgesetzt (ohne handgemalte Bilder anzufassen):** Palette im
generatorseitigen Quellcode, deutsche Labels, aktiver 85er-Katalog,
Korrektur-/Zuordnungsvorgaben und diese Richtlinie.

**Noch offen:** Individuelle Neuzeichnung der fehlerhaften Motive,
Freigabe der restlichen 69 Bilder, Anwendung der neuen Rahmenfarben
auf die handgemalten PNGs, Übernahme als 64×64-Mod-Texturen und
Ingame-Prüfung in RimWorld 1.7. Ein erfolgreicher CI-Build belegt
nicht die Bildqualität und ersetzt keinen Spieltest.

## AP8.8 – Ergänzung

Drei neue Motive (Frostkugel, Glutkugel, Phasing) haben keine historischen Bildplätze und sind noch nicht grafisch freigegeben. Perfekter Skip L6 → L10, Zeitversatz L6 → L9. Die CSV-Datei führt neue historische Plätze mit 0/0. Alte Dateinamen mit 82 bleiben als stabile Links erhalten.
