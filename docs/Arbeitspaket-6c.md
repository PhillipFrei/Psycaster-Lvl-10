# Arbeitspaket 6c – Feinschliff der 87 Gizmos

**Stand: 11.12.2026 · RimWorld 1.7 · Entwicklungsfassung.**

## Ziel

Die 87 **bereits in AP6b individuell gestalteten** Gizmos bleiben in ihrer
inhaltlichen Aussage und im gleichen schlichten Look erhalten. AP6c
verbessert ausschließlich die technische und gestalterische Ausführung.

## Umgesetzte Änderungen

- **Gleichmäßigerer Maßstab und Zentrierung:** Jedes der 87 Motive wird zunächst
  auf einer transparenten, vom Rahmen getrennten Ebene gezeichnet.
  Anschließend wird die tatsächliche Motivgröße ermittelt und innerhalb
  einer einheitlichen **38 × 34 Pixel** großen sicheren Fläche proportional
  eingepasst. Es gibt keine Verzerrung, keine zwangsweise Vergrößerung
  filigraner Motive um mehr als 22 % und keine abgeschnittenen Bildteile.
- **Kantenqualität:** Die interne Auflösung steigt von **3× auf 4×**.
  Die fertigen PNGs bleiben **64 × 64 Pixel** groß und verwenden hochwertiges
  LANCZOS-Downsampling.
- **Runde Linienenden:** Kräftigere Linien (ab 3 px) erhalten gleichmäßig
  gerundete Endpunkte. Die feinen 2-px-Akzentstriche bleiben scharf, damit
  kleine Illustrationen nicht durch zu dicke Linien überladen werden.
- **Lesbarkeit:** Das zentrale Motiv sitzt bei (32,27), bleibt im
  Hauptbereich x=11…53 / y=9…46 und stößt weder an den Rahmen
  noch an die untere Trennlinie bei y=49.
- **Keine Stiländerung:** Das vorhandene Dunkelblau, die levelabhängigen
  Rahmenfarben, weißen Motive, kleinen Akzentdetails, Kürzel und
  Levelnummern wurden **nicht** durch realistische oder aufwendigere
  Illustrationen ersetzt.
- **Motivgleichheit:** Flammenschuss bleibt der Feuerball mit Bewegungslinien;
  Ignite das Streichholz; Unmake der zerfallende Würfel usw.
  Die 87 eigenständigen Motive aus AP6b bleiben unverändert.

## Validierung

`scripts/generate_gizmos.py` überprüft weiterhin:
1. Genau 87 AbilityDefs und 87 eindeutige Icon-Namen.
2. Genau 87 passende Symbolzuordnungen.
3. Keine leeren Zeichnungen, keine Motive außerhalb der sicheren Fläche.
4. 87 unterschiedliche zentrale weiße Silhouetten (Farben, Nummern und
   Beschriftungen zählen dabei nicht zur Unterscheidung).
5. Alle 87 erzeugten PNGs sind vorhanden und werden in die Mod-ZIP kopiert.

Der GitHub-Actions-Build kompiliert anschließend unverändert das C#-Projekt.
Die bisherige AP6a-Funktionalität (Archotech-Aktivität im Mod-Menü,
Neuroformer-Leuchten und passive Psyfokusregeneration) und sämtliche
87 Psycast-Effekte werden von dieser reinen Grafiküberarbeitung nicht verändert.

## Betroffene Dateien

- `scripts/gizmo_symbols.py`: konsistente 4×-Konturen mit runden Endpunkten.
- `scripts/generate_gizmos.py`: zentrierte, einheitliche Motivfläche,
  proportionaler Maßstab und Überlappungsprüfungen.

**Ausstehend:** Prüfung der tatsächlichen Lesbarkeit in RimWorld 1.7 bei
verschiedenen UI-Skalierungen; ein grüner GitHub-Build ersetzt
keinen Ingame-Test.
