# Arbeitspaket 6d – Lesbarkeit der Gizmo-Piktogramme

**Stand: 11.12.2026 · RimWorld 1.7 · Entwicklungsfassung.**

## Anlass

Die bisherigen AP6c-Icons sind formal einzigartig und einheitlich, jedoch
sind einige Formen in der tatsächlichen Spielgröße schwer erkennbar.
Die neue Version ist eine **gezielte Vereinfachung statt eines Stilwechsels**.

## Änderungen

Eine separate Datei `scripts/gizmo_refinements.py` enthält **22 gezielt neu
komponierte Motive**. Die Hauptideen der vorherigen Bilder bleiben erhalten,
aber das Hauptmotiv wird größer und erhält weniger kleine Linien und
Nebenelemente. `scripts/gizmo_symbols.py` übernimmt sie für genau diese
Namen. Alle **65 übrigen Symbolzeichnungen bleiben unverändert**.

Die priorisierten 14:
1. **Deep Regeneration:** großes geheiltes Knochenmotiv mit Heilkreuz,
   nicht mehr viele parallel verlaufende Balken.
2. **Organ Skip:** großes deutliches Organ, kleine Portalbögen.
3. **Graftskip:** zwei Gliedmaßen mit einem kräftigen Übertragungspfeil.
4. **Archofire Beam:** breiter einzelner Strahl mit klarer Einschlagstelle.
5. **Jitterskip:** ein großer ausweichender Pawn, Geschoss, Ausweichpfeil.
6. **Phase:** eine einzelne größere Figur geht sichtbar durch eine Wand.
7. **Mass Stun:** drei klar getrennte Figuren, ein gemeinsamer Blitz.
8. **Entomb:** große Figur zwischen zwei starken gemauerten Wänden.
9. **Firestorm:** drei getrennte Flammen um einen Wirbel.
10. **Fate Weaving Group:** drei große verbundene Schicksalsknoten.
11. **Despair Pulse:** ein großes trauriges Gesicht und ausgehende Wellen.
12. **Psychic Feedback:** Kopf, große abprallende psychische Welle.
13. **Mind Control:** ein großer Kopf mit zwei kräftigen Marionettenfäden.
14. **Transcendent Causality:** Pawn hinter einer Schutzbarriere;
    sichtbar gestopptes tödliches Geschoss.

Weitere acht besser unterscheidbare Varianten:
- **Gamma Ray:** schmaler Energiestrahl statt Zielkreuz.
- **Entropic Focus:** Energiepfeile laden einen Kopf auf.
- **Fate Weaving:** einzelner klarer Achterknoten statt rundes Zeitmotiv.
- **Kinetic Shield I:** einzelner Schild gegen ein Projektil.
- **Kinetic Shield II:** mehrlagiger Schild gegen drei Projektile.
- **Healing Boost II:** klares großes Herz mit zwei Heilmarkierungen.
- **Extend:** Reichweitenring mit zwei gegensätzlichen Pfeilen.
- **Psychic Barrier:** abgeschlossene Psi-Blase mit klarer Abwehrwirkung.

## Einheitlichkeit und technische Kontrolle

- Rahmen, Hintergründe, Level-Farben, Beschriftungen, Nummern, PNG-Größe
  64×64 px und vierfaches Antialiasing bleiben exakt wie in AP6c.
- Die Bilder werden weiterhin aus `scripts/generate_gizmos.py` generiert.
- Der Generator stellt sicher, dass genau 87 definierte Psycasts, 87 PNGs
  und 87 unterschiedliche Hauptsilhouetten vorhanden sind.
- Die Zielprüfung erfolgt **auch anhand von Vorschauen in 32×32 und 48×48 px**;
  diese Vorschauen sind nur zur visuellen Prüfung und werden nicht als
  separate Texturen im Mod mitgeliefert.
- Der GitHub-Actions-Build kompiliert wie bisher die vollständige RimWorld-1.7-
  Entwicklungsmod mit allen AP1–AP6-Funktionen.

**Unverändert:** Alle 87 Psycast-Funktionen, die Psylink-10-Aufstiege,
transzendierten Neuroformer, Archotech-Splinter-Aktivität im Mod-Menü,
Reset-Mechanik und die dauerhafte Psyfokusregeneration nach Boss-Sieg.

## Noch offen

- Echte Sichtprüfung im Spiel bei UI-Skalierung und unterschiedlichem
  Bildschirmhintergrund.
- Vollständige Spieltests der 87 Psycasts und des Bosses.

Ein erfolgreicher GitHub-CI-Build ersetzt den RimWorld-Ingame-Test nicht.
