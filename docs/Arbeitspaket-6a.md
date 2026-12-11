# Arbeitspaket 6a – 87 einfache Gizmo-Icons, Neuroformer-Leuchten und Archotech-UI

**Stand: 11.12.2026 · RimWorld 1.7 · Entwicklungsfassung.** Die vorhandenen 87 AbilityDefs verwenden jetzt **87 eindeutige eigene 64×64-RGBA-PNGs** mit durchgängiger minimalistischer Bildsprache. Die Bilddateien werden vor jedem GitHub-Actions-Build aus dem Skript generiert und in die installierbare Mod-ZIP kopiert. **Keine fremden Bilddateien oder Fonts werden mitgeliefert.**

## Gizmo-Konzept

- Dunkles, abgerundetes Feld mit weißem zentralem Piktogramm.
- Akzentfarbe nach Psycast-Level: Level 1 Cyan, 2 Blau, 3 Türkis, 4 Grün, 5 Violett, 6 Indigo, 7 Gold, 8 Orange, 9 Rot, 10 helles Archotech-Gold.
- 24 einfache Symbolfamilien: Flamme, Frost, Heilung/Herz, Geschwindigkeit, Schild, Stimmung/Mond, Lernen/Buch, Arbeit, Blitz, Regen, Auge, Falle, Schwert, Gewehr, Portal, Gravitation, Meteor, Zyklus, Batterie, Pflanze, Pfeile, Stern, Chemfuel-Tropfen, Schädel und Tierpfote.
- Kleine Abkürzungen und eine kleine eindeutige Nummer innerhalb jeder Stufe verhindern Verwechslungen von Varianten wie Geschwindigkeit I/II/III und Healing Bloom I/II.
- Jeder Pfad lautet `Textures/PCL10/Abilities/PCL10_<DefName>.png` und wird in der passenden AbilityDef durch `<iconPath>PCL10/Abilities/PCL10_<DefName></iconPath>` referenziert.
- Das Skript `scripts/generate_gizmos.py` liest **alle tatsächlich vorhandenen** AbilityDefs und bricht bei unvollständiger Zuordnung oder doppelten Namen ab; genau 87 PNGs werden erzeugt.

### Transzendierter Neuroformer

Der Gegenstand behält die bekannte Vanilla-Silhouette (`Things/Item/Special/PsylinkNeuroformer`) und bekommt im XML:

- einen deutlich sichtbaren **helltürkisen Farbton** `(0.38,0.93,1)`, auch zur Unterscheidung im Inventar;
- einen **dezenten türkisfarbenen Lichtschein** von Radius **2,3 Feldern**, solange der Gegenstand auf der Karte liegt.

Damit sind normale und transzendierte Neuroformer unterscheidbar, ohne die Vanilla-Datei zu kopieren, eigene fremde Texturen zu verändern oder einen komplexen animierten Shader zu implementieren. **Ein einzelner Leuchtstreifen über der Textur ist nicht Teil dieser Basisversion.** Möglich wäre später ein separates Overlay.

### Archotech-Aktivität im Mod-Menü

Unter **Optionen → Mod-Einstellungen → Psycaster Level 1–10** gibt es jetzt unter dem Aktivieren-Schalter und der Intensität:

- eine scrollbare Liste aller **geladenen Karten**, mit Kennzeichnung der aktuell betrachteten Karte;
- **Zähler und Balken** für die Aktivität bis zur Schwelle 3.000;
- Status wie „keine Vorwarnung“, „Splinter angekündigt“, „Boss aktiv“ oder „Ereignis-Cooldown“;
- einen **„Aktivität zurücksetzen“**-Button pro Karte.

Reset löscht nur die **Aktivität** und eine **ausstehende Warnung** dieser Karte. Er vernichtet **keinen aktiven Boss**, verändert **nicht** den Mindestabstand seit dem letzten Ereignis und beeinflusst andere Karten nicht. Die Werte stammen aus dem bereits speicherbaren `MapComponent_AP5ArchotechActivity`, nicht aus einer zweiten oder globalen Fake-Anzeige. Ohne geladenen Spielstand zeigt das Menü einen entsprechenden Hinweis.

### Sieg-Belohnung: automatische Psyfokusregeneration

Das bereits vorhandene **dauerhafte** Hediff `PCL10_ArchotechResonanceHD` bekommt `HediffComp_AP5PassivePsyfocus`.

- **Alle 1.250 Ticks (0,5 Spielstunden): +0,10 Psyfokus**, also **+10 Prozentpunkte** der vollständigen Leiste.
- Bei 100 % Psyfokus endet die weitere Auffüllung; es geht **niemals über 100 %**.
- Die Teilzeit bis zum nächsten Regenerationsimpuls wird **im Spielstand gespeichert**.
- Der Effekt bleibt **permanent**, solange die Archotech-Resonanz vorhanden ist.
- Die bisherigen Boni **+15 Neuralhitze-Kapazität** und **+25 % Neuralhitze-Erholung** bleiben erhalten.
- Die Belohnung wird nicht gestapelt und vergibt keinen zufälligen Psycast.

## Relevante Quelldateien

- `scripts/generate_gizmos.py`: originale, deterministisch generierte Piktogramme.
- `.github/workflows/build-preview.yml`: installiert Pillow im temporären Virtualenv, erzeugt und validiert 87 PNGs, packt das neue `Textures/`-Verzeichnis ein.
- `1.7/Defs/AbilityDefs/PCL10_*.xml`: alle 87 individuellen `iconPath`-Verweise.
- `1.7/Defs/ThingDefs/PCL10_TranscendedNeuroformer.xml`: Tint und Glower.
- `1.7/Source/PsycasterLevel10Mod.cs`: Mod-Menü mit Live-Kartenbalken und Reset.
- `1.7/Source/PCL10_AP5Activity.cs`: Auskunft über Vorwarnung/Cooldown und sicherer Reset.
- `1.7/Source/PCL10_AP5PassivePsyfocus.cs`: persistente, exakt getaktete automatische Fokus-Regeneration.
- `1.7/Defs/HediffDefs/PCL10_AP5SplinterHediffs.xml`: neue Reward-Komponente.
- `Languages/German/Keyed/PCL10_AP5.xml`, `Languages/English/Keyed/PCL10_AP5.xml`, `Languages/German/DefInjected/HediffDef/PCL10_AP5SplinterHediffs.xml`: übersetzte Texte.

## Testpflicht vor Version 1.0

- [ ] Mod und alle 87 IconPaths im echten RimWorld 1.7 fehlerfrei laden; Icon-Lesbarkeit in der Gizmo-Leiste prüfen.
- [ ] Glow und Türkis-Tint bei normalem/transzendiertem Neuroformer auf Karte, in Lager und im Inventar vergleichen.
- [ ] Kartenliste mit 0/1/mehreren Maps, Map-Wechsel und Spielstand-Neuladen prüfen.
- [ ] Reset vor/nach der Warnung, während eines Bosskampfs, und unter Cooldown testen.
- [ ] Psyfokus nach 1.249, 1.250 und 2.500 Ticks messen; Ergebnis exakt +10/+20 Prozentpunkte; bei 100 % gekappt.
- [ ] Resonanz-Belohnung nach Save/Load, nach mehrfachem Sieg und mit anderen Psyfokus-Mods prüfen.

**Kein neuer Spieltest wurde durchgeführt.** Der CI-Build prüft Struktur, Bilddateien und Kompilierung, aber nicht das Laden oder Verhalten in RimWorld.
