# Psycaster Level 1–10 – RimWorld 1.7

Eigenständiges Psycaster-Projekt mit frei wählbaren Psycasts, Archotech-Neuroformern, 10 Psylink-Leveln und später einem Archotech-Splinter-Boss.

**Status (07.12.2026): AP1 bis AP3 als Code umgesetzt und per GitHub Actions kompiliert. 60 von 87 geplanten Psycasts sind definiert. Noch kein RimWorld-Laufzeittest; kein Workshop-Release.**

## Technischer Stand

- **[AP1 – Levels 1–10, freie Auswahl und transzendierte Neuroformer](docs/Arbeitspaket-1.md)**. Normale Neuroformer bis Level 6, danach Archotech-Kanalisierung. Auswahl-Queue und Fortschritt überstehen Speichern und Laden (Code vorhanden, Spieltest fehlt).
- **[AP2 – Unterstützung und Versorgung](docs/Arbeitspaket-2.md)**. 24 neu definierte Psycasts zusätzlich zu den vier AP1-Prototypen: Raumheizung/-kühlung, Blutstillung, Healing Boost I/II, Deep Regeneration, Psychic Healing, Bloom, Speed I–III, Lernrate, 10.000-XP-Skillwahl, Arbeitseifer I/II, Stimmung/Bedürfnisse, Tierbindung, Akku, Reparatur, Steinblöcke, Regen, Entropic Focus.
- **[AP3 – Kampf, Schilde, Fate Weaving, Feuer und Kontrolle](docs/Arbeitspaket-3.md)**. 32 zusätzliche Psycasts samt eigener Schadens-/Schutzsysteme, Fallen, Reflexion, Skipscreen und deutschen Texten. Ein Gameplaytest steht aus.
- **[Gesamtplan für Version 1.0](docs/Implementierungsplan-1.7.md)** und **[Liste aller 87 Zauber](docs/Zauberplanung.md)**.
- **[Untersuchte Änderungen aus deinen Referenz-ZIPs](docs/Importierte-Anpassungen.md)**; Cooler Psycasts und Sleepy's dienen als Referenz, nicht als Pflichtmods.

### Wichtige Balance

- **Geschwindigkeit III:** Bewegung +300 % (×4); Zieltempo sowie Nah- und Fernkampftempo +150 % (Ziel-/Cooldown-Zeit ×0,4); Terrain-Bewegungsmalus −50 %; 48 Spielstunden.
- **Hämostase:** Blutungsfaktor exakt 0 für 12 Stunden.
- **Wärme-/Kältekugeln:** 24 °C / 16 °C als Regelziel des geschlossenen Raums für je drei Spieltage. Tatsächliche Temperatur hängt auch von Raumgröße und Wärmeverlust ab.
- **Learn:** 10.000 Basis-XP und Fertigkeitsauswahl, multipliziert mit psychischer Sensitivität des Ziels.

### Voraussetzungen und Entwicklungs-Build

- RimWorld **1.7** mit **Royalty** und **Harmony**.
- GitHub Actions baut den C#-Code mit `.NET 10` und `Krafs.Rimworld.Ref 1.7.5028`; keine proprietären Spiel-DLLs im Repository.
- Unter **Actions → Build RimWorld 1.7 AP1–AP3 internal test → Artifacts** liegt die interne ZIP. Beim Entpacken bleibt der Ordner `Psycaster-Lvl-10`. **Vor Spieltests keine bisher verwendeten Mods löschen und die Preview nicht als Ersatz installieren.**
- XML-Syntax, AP1-Protokoll und AP2-/AP3-Verknüpfungen werden automatisch validiert. Ein grüner Build garantiert noch keine fehlerfreie RimWorld-Ausführung.

## Noch ausstehend

- AP3: **Als Code angelegt (32 Fähigkeiten)**, Gameplay- und Kompatibilitätstests stehen aus.
- AP4: verbleibende **27 Psycasts**: unter anderem Gamma Ray, Gravity Pulse, Portal, Mind Control, Reverse Time, Unmake und fehlende Spezialfähigkeiten.
- AP5: Archotech Splinter mit Ereigniskette und Belohnung.
- AP6: endgültige Icons, Namen, VFX und deutsche/englische Kurzbeschreibungen.
- AP7: Integration, Laufzeittests, Fehlerkorrekturen, Workshop-fertige Version 1.0 mit **allen 87 tatsächlich wirksamen Psycasts**.

**Mod-Ordner:** `Psycaster-Lvl-10` – **PackageId:** `phillipfrei.psycasterlvl10`. Beide zwischen Versionen nicht ändern.
