## AP10 — handelbare Psytrainer und freigegebene AP9-Gizmos

Alle 85 eigenen Psycasts besitzen automatisch erzeugte Psytrainer. Marktwerte Level 1–10: 1.000 / 2.000 / 3.500 / 5.000 / 7.500 / 10.000 / 15.000 / 20.000 / 30.000 / 50.000 Silber. Tatsächliche Handelspreise hängen von Handelsmodifikatoren ab. Exotische Händler, Outlander-/imperiale Siedlungen, imperiale Karawanen und die fünf Vanilla-Orbitalhändler erhalten 1–3 verschiedene eigene Psytrainer pro neuem Sortiment; höhere Level sind seltener. Keine Herstellung. Vanilla-Preise und kostenlose Fähigkeitswahl bleiben unverändert.

Alle 85 PNGs stammen byteidentisch aus AP9; der frühere Bildgenerator ist deaktiviert. Details und offene Spieltests: [AP10-Prüfung](docs/AP10-Psytrainer.md). Ein erfolgreicher Build ersetzt keinen Ingame-Test.

---

# Psycaster Level 1–10 – RimWorld 1.7

Eigenständiges Psycaster-Projekt mit frei wählbaren Psycasts, Archotech-Neuroformern, 10 Psylink-Leveln und später einem Archotech-Splinter-Boss.

**Neue verbindliche Gizmo-Regeln:** [82er-Katalog, 10 Level-Farben und Korrekturplan](docs/Gizmo-Spezifikation-82.md). Rahmenfolge Türkis → Blau → **Indigo** → Lavendel → Flieder → Violett → Magenta → Rosé → Rot → **Hellgold** (ohne Grün). Die fünf historischen Streichungen und fünf Levelwechsel werden übernommen. Fünf gemischtsprachige Anzeigenamen sind jetzt durch deutsche Labels ersetzt. **Die handgemalten Entwürfe wurden dabei nicht neu generiert oder verändert**; die 13 noch ungeeigneten Motive bleiben als offene Aufgaben markiert.

**Stand 11.12.2026:** **85 aktive Psycasts** nach fünf historischen Streichungen, weiteren Levelwechseln und drei neuen Fähigkeiten. Die historischen Arbeitspakete AP1–AP6 umfassten ursprünglich 87, weshalb die dortigen 87er-Angaben archivierte Entwicklungsstände beschreiben. Die bisherigen AP6d-Gizmos werden vorerst für die 85 verbliebenen Fähigkeiten generiert; ein neuer Icon-Stil ist geplant. Archotech Splinter (AP5) ist kompiliert. **Echter RimWorld-Spieltest fehlt; kein Workshop-Release.**

## Technischer Stand

- **[AP1 – Levels 1–10, freie Auswahl und transzendierte Neuroformer](docs/Arbeitspaket-1.md)**. Normale Neuroformer bis Level 6, danach Archotech-Kanalisierung. Auswahl-Queue und Fortschritt überstehen Speichern und Laden (Code vorhanden, Spieltest fehlt).
- **[AP2 – Unterstützung und Versorgung](docs/Arbeitspaket-2.md)**. 24 neu definierte Psycasts zusätzlich zu den vier AP1-Prototypen: Raumheizung/-kühlung, Blutstillung, Healing Boost I/II, Deep Regeneration, Psychic Healing, Bloom, Speed I–III, Lernrate, 10.000-XP-Skillwahl, Arbeitseifer I/II, Stimmung/Bedürfnisse, Tierbindung, Akku, Reparatur, Steinblöcke, Regen, Entropic Focus.
- **[AP3 – Kampf, Schilde, Fate Weaving, Feuer und Kontrolle](docs/Arbeitspaket-3.md)**. 32 zusätzliche Psycasts samt eigener Schadens-/Schutzsysteme, Fallen, Reflexion, Skipscreen und deutschen Texten. Ein Gameplaytest steht aus.
- **[AP4 – 27 fehlende Psycasts und AP3-Nacharbeiten](docs/Arbeitspaket-4.md)**. Zeitversatz, Portale, Mind Control, Gamma Ray, Gravity Pulse, Reverse Time, Unmake und Level 10; realer Flammenschuss-Projektilflug, Dart-Skyfaller und chemische Brennfelder. Nicht sämtliche Wirkungen entsprechen schon in jedem Detail dem ursprünglichen Ziel.
- **[AP5 – Archotech Splinter](docs/Arbeitspaket-5.md)**. Kartenlokale Aktivität durch Level-7–10-Casts, 3000er-Schwelle, Warnung, eigener Bosskampf mit Schild, kontrolliertem Psycaster, dauerhafter Resonanzbelohnung oder Brandmal. Bei Combat Extended deaktiviert. **RimWorld-Spieltest fehlt.**
- **[AP6a – 87 einfache Gizmo-Bilder, transzendierter Neuroformer und Archotech-UI](docs/Arbeitspaket-6a.md)**. Jeder Psycast hat ein eigenes 64×64-PNG, transzendierte Neuroformer sind helltürkis mit schwachem Glow, im Mod-Menü stehen Aktivitätsbalken und Reset pro Karte zur Verfügung. Splinter-Sieg gewährt zusätzlich permanent 10 % Psyfokus je halbe Spielstunde.
- **[AP6b – 87 unverwechselbare Hauptsymbole](docs/Arbeitspaket-6b.md)**. Die vorherigen 62 überzähligen Wiederholungen sind durch 87 individuell gezeichnete, bewusst gleich einfache Motive ersetzt. Farben, Rahmen, Größe und Kennungen bleiben unverändert.
- **[AP6c – Feinschliff der 87 Gizmos](docs/Arbeitspaket-6c.md)**. Alle Motive bleiben erhalten; einheitliche Bildgrößen und Zentrierung, sauberere gerundete Konturen und 4× Kantenglättung verbessern die Lesbarkeit. Alle 87 PNGs werden ohne Änderung an den Psycast-Effekten neu erzeugt.
- **[AP6d – bessere Lesbarkeit der Gizmos](docs/Arbeitspaket-6d.md)**. 22 bisher schwer erkennbare oder leicht verwechselbare Piktogramme wurden gezielt vereinfacht; Motividee, Level-Farben, Rahmen und Beschriftungen bleiben erhalten. Die Bilder wurden zusätzlich in 32×32 und 48×48 begutachtet.
- **[Aktueller Katalog: 85 Psycasts](docs/Faehigkeitenkatalog-82.md)**, **[Balanceentscheidungen](docs/Balancebeschluesse-2026-12-11.md)** und **[AP8.1 – Level-1-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-1.md)** und **[AP8.2 – Level-2-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-2.md)** und **[AP8.3 – Level-3-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-3.md)** und **[AP8.4 – Level-4-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-4.md)** und **[AP8.5 – Level-5-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-5.md)** und **[AP8.6 – Level-6-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-6.md)** und **[AP8.7 – Level-7-Kosten/Hitze/Abklingzeit umgesetzt](docs/AP8-Balance-Level-7.md)**. [Historischer 87er-Plan](docs/Zauberplanung.md) und [älterer Gesamtplan](docs/Implementierungsplan-1.7.md) bleiben als Referenz erhalten.
- **[Untersuchte Änderungen aus deinen Referenz-ZIPs](docs/Importierte-Anpassungen.md)**; Cooler Psycasts und Sleepy's dienen als Referenz, nicht als Pflichtmods.

### Wichtige Balance

- **Geschwindigkeit III:** Bewegung +300 % (×4); Zieltempo sowie Nah- und Fernkampftempo +150 % (Ziel-/Cooldown-Zeit ×0,4); Terrain-Bewegungsmalus −50 %; 48 Spielstunden.
- **Hämostase:** Blutungsfaktor exakt 0 für 12 Stunden.
- **Wärme-/Kältekugeln:** 24 °C / 16 °C als Regelziel des geschlossenen Raums für je drei Spieltage. Tatsächliche Temperatur hängt auch von Raumgröße und Wärmeverlust ab.
- **Learn:** 10.000 Basis-XP und Fertigkeitsauswahl, multipliziert mit psychischer Sensitivität des Ziels.

### Voraussetzungen und Entwicklungs-Build

- RimWorld **1.7** mit **Royalty**, **Biotech** (Fertility-Stat) und **Harmony**.
- GitHub Actions baut den C#-Code mit `.NET 10` und `Krafs.Rimworld.Ref 1.7.5028`; keine proprietären Spiel-DLLs im Repository.
- Unter **Actions → Build RimWorld 1.7 AP1–AP5 internal test → Artifacts** liegt die interne ZIP. Beim Entpacken bleibt der Ordner `Psycaster-Lvl-10`. **Vor Spieltests keine bisher verwendeten Mods löschen und die Preview nicht als Ersatz installieren.**
- XML-Syntax, AP1-Protokoll und AP2-/AP3-/AP4-/AP5-Verknüpfungen, die neue 82er-Levelverteilung, 85 erzeugte Icon-PNGs, die neuen Resonanzwerte und Splinter-Parameter werden automatisch validiert. Ein grüner Build garantiert noch keine fehlerfreie RimWorld-Ausführung.

## Noch ausstehend

- AP3: **31 aktive AP3-Fähigkeiten** nach Entfernen von Gruppen-Schicksalsweben; Gameplay- und Kompatibilitätstests stehen aus.
- AP4: **24 aktive AP4-Fähigkeiten** nach drei Streichungen; offene Fidelity-Aufgaben sind in [AP4](docs/Arbeitspaket-4.md) dokumentiert (u. a. fliegender Reverse-Gravity-Flyer, Perfect-Skip-Ghostrotation, echter Phase-Dauerzustand, vollständiger Barrier-Drittmodschutz).
- AP5: Archotech Splinter als C#-/XML-Code vorhanden. Originalmodell und umfassende CE-/Spielstand-/Boss-Verifikation fehlen. Referenz: [AP5-Testmatrix](docs/Arbeitspaket-5.md).
- AP6: **85 verschieden gezeichnete minimalistische Basis-Gizmos werden beim Build automatisch erzeugt und auf identische Silhouetten geprüft**. AP6d vereinfacht 22 Motive für eine bessere Lesbarkeit. Hochwertige Spezial-VFX, Boss-/Psycast-Animationen und abschließende UI-Sichtung fehlen noch.
- AP7: Integration, Laufzeittests, Fehlerkorrekturen, Workshop-fertige Version 1.0 erst nach tatsächlichem Nachweis der korrekten Funktion **aller 85 Psycasts** und AP5-Splinter.

**Mod-Ordner:** `Psycaster-Lvl-10` – **PackageId:** `phillipfrei.psycasterlvl10`. Beide zwischen Versionen nicht ändern.

## AP8.8 – Temperatur und Phasing

Siehe [AP8.8](docs/AP8.8-Temperatur-Phasing.md). Vanilla Expanded Framework ist jetzt eine Pflichtabhängigkeit. Phasensprung bleibt unverändert. Kein Ingame-Test.

## AP11 – Optionale KI-Kompatibilität

[KI-Brücke, Positivliste, Stufen 7–10 und offene Tests](docs/AP11-KI-Kompatibilitaet.md). AI Can Use Psycasts ist optional. AP9-Gizmos und AP10-Psytrainer unverändert.

## AP12.1 – Eigenständige Psycast-KI (experimentell)

[AP12.1 Stand und offene Abnahme](docs/AP12-KI.md). Kein vollständiges AP12, keine Ingame-Abnahme.
