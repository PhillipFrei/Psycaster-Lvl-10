# AP14 – erneute inhaltliche und grafische Fähigkeitsprüfung
Stand: 12.12.2026. Basis: Build 291 (AP14.1-G01), Commit 29f91665a6b3284d81edb955e5580e7b53d04de1.

Der Nutzer verlangt vor dem Fähigkeitenspieltest einen vollständigen Durchgang aller 85 Fähigkeiten und die Korrektur wesentlicher fehlender Wirkungen und Weltgrafiken. Levelweise besprechen, Freigaben festhalten, anschließend gezielt implementieren und prüfen. G01-Retest bleibt offen. Keine vorsorglichen Fremdmod-, KI- oder sonstigen Balanceänderungen. 85 freigegebene Gizmos, technische IDs und nicht ausdrücklich geänderte Werte erhalten. Neue Weltgrafiken getrennt von Gizmos. Keine Spielabnahme aus statischer Prüfung ableiten.

## Level 1 – 9/9 besprochen und freigegeben
| ID | Freigegebene Änderung |
|---|---|
| PCL10_SpeedI | Dezente psychische Laufspur nur bei Bewegung während der Wirkung. |
| PCL10_ColdOrb | Eigene schwebende Eiskugel statt Neuroformer, blaues Leuchten und Frostpartikel. Nur kühlen bis 16 °C. |
| PCL10_WarmOrb | Eigene schwebende Feuer-/Energiekugel statt Neuroformer, warmes Leuchten und leichte Flammenanimation. Nur heizen bis 24 °C. |
| PCL10_Haemostasis | Bestehende Blutungen dauerhaft stillen, zusätzlich 12 Spielstunden vollständiger Blutungsschutz, auch für neu entstehende Verletzungen; keine Wundheilung oder Blutregeneration. Interpretation der Nutzerformulierung „12 stunden plus bestehende“. Kurzer rötlich-weißer Heilungsimpuls. |
| PCL10_HealingBoostI | Schwach pulsierende grüne Heilaura für die Wirkungsdauer; bestehende Wirkung behalten. |
| PCL10_Brickgate | Zielprüfung auf tatsächlich umwandelbare Steinbrocken, sichtbare kurze Steinzerfallsanimation. Bestehende Menge und Gesteinsart behalten. |
| PCL10_FateWeaving | Drei statt eines qualifizierenden Treffers abfangen, maximal 12 Stunden, sichtbarer Schimmer, Anzeige der verbleibenden Ladungen. Ladungen beim Speichern/Laden erhalten. Andere Schutzfähigkeiten, insbesondere Transzendente Kausalität, nicht ändern. |
| PCL10_Ignite | Pawns und Bodenfelder gezielt entzünden, sichtbarer Flammenstoß bei Aktivierung. |
| PCL10_Despair | Nur feindliche Pawns mit Stimmungsbedürfnis als Ziele, dunkelvioletter Impuls und dezente Zustandsaura. |

Alle neun freigegeben; Umsetzung, Grafikproduktion, Build, Spieltest und Abnahme noch offen. Wirkungs-/Zieländerungen mit DE/EN-Beschreibungen, Testverträgen und Save/Load prüfen; existierende native APIs anhand bereitgestellter RimWorld-1.7-Referenzen verifizieren. Keine fremden Dateien ins Repository übernehmen.

## Übergreifende offene Anforderungen
- Alle eingefärbten Neuroformer-Platzhalter für beschworene Objekte durch passende Weltgrafiken ersetzen; tatsächlichen transzendierten Neuroformer gesondert beurteilen. Vollständiges Inventar am aktuellen Quellcode verifizieren. Keine ungenutzten Fähigkeiten reaktivieren.
- Weltraumschrott: eigene metallische Einschlagsgrafik; verwertbare Schrottteile und genaue Wirkung gesondert besprechen.
- Meteor: nach Einschlag abbaubaren Erzbrocken erzeugen (verbindlich); Erzart, Menge und Verteilung beim zuständigen Level besprechen. Nicht automatisch auf andere Skyfaller-Fähigkeiten übertragen.
- Flammenschuss: sichtbares Feuerprojektil besprechen.

Nächster Review: Level 2 (9 Fähigkeiten laut verbindlicher AP13.9-Testmatrix). Stand inhaltliche Freigabe: 9/85. Spielabnahme: 0/85.

## Verbindliche Farbgestaltung der neuen Effekte
Nutzerfreigabe 12.12.2026: Psychische Laufspuren, Auren, Schimmer, Impulse und magische Partikel verwenden die bereits festgelegte Farbe des jeweiligen Psylink-Levels. Die exakten Farben aus der freigegebenen Gizmo-Farbpalette übernehmen, nicht neu bestimmen. Elementare Hauptmotive behalten ihre natürliche Material-/Elementfarbe; ergänzende psychische Akzente verwenden die Level-Farbe. Keine Änderung der freigegebenen Gizmos. Animationen und Partikel performant und dezent umsetzen. Technische Details ohne Änderung der vereinbarten Wirkung können ausgearbeitet werden; weitere wirkungsrelevante Entscheidungen im jeweiligen Level-Review festhalten.

## Aktualisierter Ablauf und übergreifende Nutzerentscheidungen
Diese Vorgaben ersetzen widersprechende frühere Ablauf- und Fraktionsregeln dieses Dokuments. Keine vorgelagerte Einzelbesprechung der Level 2–10 erforderlich. Vor dem gemeinsamen Spieltest vollständiges Inventar aller benötigten Weltgrafiken anhand der aktiven Fähigkeiten und beschworenen Objekte prüfen; fehlende Grafiken produzieren, technisch integrieren und prüfen. Bereits genehmigte Änderungen Level 1 umsetzen. Soll-Ist-Abgleich und visuelle Beurteilung aller 85 Fähigkeiten erfolgen im Spiel; keine statische Prüfung als Spielabnahme ausgeben.
- Meteor: normaler abbaubarer Meteoriten-Erzhaufen wie im Grundspiel, möglichst native ThingSetMakerDef Meteorite mit ThingSetMaker_Meteorite nutzen. Bestehende Zauberwirkung erhalten, unbeabsichtigten doppelten Explosionsschaden vermeiden. Größe/Erztyp aus nativer Generierung.
- Weltraumschrott: 5–6 verwertbare Teile je Einschlag; seltene Archotech-/Exoschreiterteile möglich. Exakte Defs, Loot-Generatoren und Wahrscheinlichkeiten vor Implementierung verifizieren; noch keine Prozentzahl beschlossen. Native ShipChunk/ShipChunkIncoming und gewichtete ThingSetMaker_RandomOption in Core-Defs vorhanden. Kein hartes Fremdmod-Dependency ohne Freigabe.
- Alle Zaubersprüche unabhängig von Fraktionszugehörigkeit nutzbar (eigene, verbündete, neutrale, feindliche Ziele), auch negative Zauber. Entsprechende Fraktionsfilter im Code und XML prüfen, einschließlich Flächenwirkung. Nur funktional notwendige Zieltypbeschränkungen, z. B. Stimmungseffekt benötigt Stimmungsbedürfnis; keine willkürlichen Immunitäten. Frühere Level-1-Freigabe 'nur feindliche' bei Verzweiflung damit ersetzt.
- Persistenz: Dauer, Ladungen, beschworene Objekte und laufende Wirkungen beim Speichern/Laden konsistent erhalten; keine unbeabsichtigte Erneuerung oder Duplizierung. Performance: sparsame rein visuelle Aktualisierungen/Partikel, keine unnötigen globalen Tick-Schleifen, kein unbeabsichtigter Einfluss auf Spielmechanik.
Quellen: bereitgestellte RimWorld 1.7 Core Defs.zip, ThingSetMakerDefs/ThingSetMakers_Misc.xml, ThingDefs_Misc/Ethereal_Skyfallers.xml und ThingDefs_Buildings/Buildings_Exotic.xml. Biotech-/Exoschreiter-Loot-Definitionen bisher nicht eindeutig verfügbar.

## AP14.4–14.9 – Freigabe 13.12.2026
AP14.4 jetzt beginnen (Level-1-Wirkungen). AP14.5 Fraktionsregeln, AP14.6 Meteor/Schrott, AP14.7 Visuals, AP14.8 technische Prüfung, AP14.9 Testbuild/Übergabe. Beute je Weltraumschrott-Einschlag: 95 % nur 5–6 native Schrottteile, 4 % zusätzlich ein Exoschreiterteil, 1 % zusätzlich ein Archotech-Körperteil. Gegenseitig ausschließende Auswahl, keine zwei Bonusdrops. Exakte Defs vor AP14.6 verifizieren. Kein neuer KI-Eingriff.

## AP14.6 – aktualisierte Beutefreigabe 13.12.2026
Die bisherige 95/4/1-Verteilung bleibt, aber der Nutzer schließt herunterfallende Körperteile ausdrücklich aus. Statt Exoschreiter-/Archotech-Körperteilen: 95 % nur 5–6 native ShipChunk-Wracks, 4 % zusätzlich ein ChunkMechanoidSlag, 1 % zusätzlich ein ComponentSpacer (technisches Bauteil, kein Implantat). Keine zufällige offene Loot-Tabelle; exakte Core-Defs erlauben ausschließlich diese Gegenstände. Bei Platzmangel keine bestehenden Objekte zerstören, weniger Wracks zulässig. Normaler Meteor: nativer ThingSetMaker_Meteorite, normale Skyfaller-Inhaltsplatzierung, bestehender eigener Einschlagschaden; keine zweite Explosion und keine Meteoritenbeute beim Kataklysmus. Laufzeitprüfung offen.
