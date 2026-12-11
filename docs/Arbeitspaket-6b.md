# Arbeitspaket 6b – 87 unverwechselbare, einheitliche Gizmo-Piktogramme

**Stand: 11.12.2026 · RimWorld 1.7 · Entwicklungsfassung.**

## Anlass

Die erste AP6a-Grafikversion verwendete **25 Hauptformen** für **87 Psycasts**.
In **19 Symbolgruppen** gab es Überschneidungen: **81 Fähigkeiten** teilten
ihre Hauptform mit anderen, damit **62 überzählige Wiederholungen**.
Die Farbe nach Level und Kürzel genügten nicht zur intuitiven Unterscheidung.

## AP6b: Einheitlicher Stil mit 87 eigenen Silhouetten

Alle 87 Hauptformen sind jetzt als eigenständige geometrische Piktogramme
in `scripts/gizmo_symbols.py` gestaltet. Niemand muss eines der früheren
Bilder von Hand bearbeiten.

**Bewusst unverändert:**
- 64×64 Pixel PNG mit transparenten Ecken, 3× Antialiasing;
- dunkler abgerundeter Hintergrund und identischer farbiger Rahmen;
- Weiß als primäre Zeichenfarbe, Level-Akzentfarbe als dezentes Detail;
- identische Position, Größe, Kürzel und laufende Nummer;
- bestehende 87 XML-`iconPath`-Verweise und sämtliche Psycast-Effekte.

**Neu:** Jede Fähigkeit hat statt eines wiederverwendeten Familienpiktogramms
ein eigenes Motiv. Beispiele:

| Fähigkeit | Eigenes Motiv |
|---|---|
| Ignite | brennendes Streichholz |
| FlameShot | Feuerball mit Bewegungslinien |
| Firestorm | umlaufende Flammen |
| ArchofireBeam | durchgehender Strahl trifft Zielringe |
| WarmOrb / ColdOrb | Sonne bzw. Schneeflocke in kugelförmigem Rahmen |
| Frostbite | vereiste Hand |
| Fate Weaving / Fate Weaving Group | ein Schicksalsknoten bzw. drei verbundene Knoten |
| Kinetic Shield I / II | einzelner Projektilschutz bzw. mehrlagiger Trefferblocker |
| Speed I / II / III | Stiefel / Läufer / drei versetzte Läufer |
| Phase / Jitterskip | Person in einer Wand / seitlicher Ausweichsprung |
| Healing Boost I / II | Herz mit einfachem Kreuz / Herz mit Kreuz und Heilwellen |
| Healing Bloom / Ascended | sechsblättrige Blume / achtblättrige Blume mit Kreis |
| Timeshunt / Portal / Perfect Skip | Sanduhr / zwei Portale / versetztes Gebäude |
| Reverse Time / Unmake | kaputte Uhr / Würfel zerfällt in einzelne Stücke |
| Meteor / Dart | Aufprall mit Krater / einzeln herabfallender Fels |
| Mind Control / Illusion | Marionettenfäden am Kopf / versetzte Doppel-Silhouette |
| Gravity Pulse / Reverse Gravity | vier zum Kern führende Pfeile / aufsteigende Person |
| Gamma Ray / Stun / Mass Stun | Trefferstrahl / Kopf und Blitz / mehrere elektrisierte Köpfe |

## Umsetzung und Validierung

- `scripts/gizmo_symbols.py`: 87 unabhängige Zeichenabläufe, ein einheitlicher Satz primitiver Konturen und Flächen. **Kein KI-Bild-/Workshop-Asset und keine fremden Fontdateien.**
- `scripts/generate_gizmos.py`: unveränderte Kartenhintergründe und Level-Palette; importiert eigene Zeichenabläufe.
- Der Generator stellt sicher, dass alle 87 Fähigkeitennamen durch einen eigenen Zeichenzweig abgedeckt sind.
- Zusätzlich wird die eigentliche **helle Silhouette im zentralen Bildbereich ohne Farben, Rahmen, Text oder laufende Nummer** geprüft. Zwei exakt gleiche Kernmasken brechen den CI-Build ab.
- Die GitHub-Actions-Pipeline erstellt weiterhin die 87 PNGs automatisch und packt sie zusammen mit dem gesamten Mod in das unverändert benannte Verzeichnis `Psycaster-Lvl-10`.

Das ist eine technische **exakte** Doppelungsprüfung. Dass sich zwei sehr ähnliche
inhaltliche Motive bei 64×64 Pixeln noch ähnlich *anfühlen*, sollte anhand der
Bildübersicht und später im RimWorld-Gizmo-Balken bewertet werden.

## Abgrenzung

Die AP6a-Änderungen an transzendierten Neuroformern (Türkis-Tint und Lichtschein),
den Aktivitätsbalken sowie Reset-Buttons im Mod-Menü und der permanenten
Splinter-Belohnung (+10 Prozentpunkte Psyfokus alle 1.250 Ticks) bleiben erhalten.

Die Verfeinerung von Animationen/VFX und die echten RimWorld-1.7-Ingame-Tests
sind weiterhin offen. **Ein erfolgreiches GitHub-Build bestätigt keine Laufzeitfunktion im Spiel.**
