# AP14 – Weltgrafik-Inventar
Basis: AP14.1-G01 Build 291 (29f91665a6b3284d81edb955e5580e7b53d04de1), Abgleich sämtlicher ThingDefs im Installations-ZIP und C# im AP13.9-Quellarchiv. 85 aktive AbilityDefs, 85 PNG-Gizmos, keine eigenen Welt-PNGs im Installationspaket. Keine Ingame-Abnahme.

## Produktionsliste
| ThingDef | Zuordnung | Größe in Zellen | Geplantes Motiv | Status |
|---|---|---|---|---|
| PCL10_ColdOrbThing | Kältekugel L1 | .95 | schwebende Eiskugel | fehlt |
| PCL10_WarmOrbThing | Wärmekugel L1 | .95 | schwebende warme Energiekugel | fehlt |
| PCL10_PsychicTrap | Fallen beschwören L2 | .6 | magische Stachelfalle, klar sichtbare Bodenform | fehlt |
| PCL10_FlameBoltProjectile | Flammenschuss L2 | .6 | Feuerprojektil | fehlt |
| PCL10_FrostOrbThing | Frostkugel L4 | .95 | stark gefrorene Kristallkugel | fehlt |
| PCL10_EmberOrbThing | Glutkugel L4 | .95 | glühender Feuerkern | fehlt |
| PCL10_SkipscreenThing | Skip-Schirm L4 | 1.2 | Schutzfeldkern, separater Feld-Effekt | fehlt |
| PCL10_DartSkyfaller | Weltraumschrott L4 | 2 | fallende Metalltrümmer | fehlt |
| PCL10_PortalThing | Portal L7 | 1.6 | offener Energiedurchgang | fehlt |
| PCL10_GravityAnchor | Gravitationsimpuls L8 | 1.6 | nach innen gerichteter Wirbel | fehlt |
| PCL10_ReverseGravityAnchor | Umgekehrte Gravitation L8 | 1.7 | nach außen/oben gerichteter Wirbel | fehlt |
| PCL10_TimeshuntRift | Zeitversatz L9 | 1.4 | Raum-Zeit-Riss | fehlt |
| PCL10_ArchotechSplinter | Boss, kein eigener Psylink-Level | 2.5 | eigenständiger Archotech-Kristall | fehlt |
| PCL10_TranscendedNeuroformer | Transzendierter Neuroformer, kein eigener Psylink-Level | nativ | erkennbar weiterentwickelter Neuroformer | fehlt |
| PCL10_CataclysmSkyfaller | Archotech-Kataklysmus L10 | 5 | eigenständiger gewaltiger Archotech-Einschlagkörper | Vorschlag, fehlt |

Weitere drei ThingDefs:
- PCL10_EmbedTrap: verbliebene Definition ohne aktive Fähigkeit PCL10_EmbedPsycast. Keine Reaktivierung; eigene Bodenrune bei Bedarf als separates Asset vorsehen.
- PCL10_ChemfuelPool: native LiquidFuel-Cluster-Grafik, G01 korrigiert; im Spiel verifizieren.
- PCL10_AP4MeteorSkyfaller: native Meteor-Grafik bewusst behalten; native Erz-Haufen-Generierung noch umzusetzen.

## Stil und technische Vorgaben
Einzelne freigestellte Weltobjekte, keine beschrifteten Icons, keine Rahmen; klare Silhouette in RimWorld-Kartenansicht. Natürliche Elementfarbe mit psychischen Akzenten in Level-Farbe. Verbindliche Palette aus docs/Gizmo-Spezifikation-82.md: L1 #51C5DD, L2 #469BEE, L3 #5D69D7, L4 #8E80E8, L5 #B386F1, L6 #A663D9, L7 #CE58C1, L8 #E87C96, L9 #EC5260, L10 #F9E1A4. Boss und Gegenstand ohne fest zugeordnetes Level erhalten keine erfundene Level-Zuordnung. Originale 85 Gizmos bleiben bytegleich. Geplante Texturen unter Textures/PCL10/World/; eigene farbige Motive nicht erneut mit altem XML-Farbwert multiplizieren. Größen zunächst erhalten. PNG-Alpha und Waylith-Kompatibilität prüfen.

## Code- und Effektprüfung
PCL10_PsylinkChoice.cs AP133Resources.SharedGraphicIds umfasst alle 13 Neuroformer-Pfade; BindNeuroformerPaths bindet nur alte Pfade an native PsychicAmplifier-Grafik um. Neue eigene Pfade müssen erhalten bleiben; DEV-Ressourcendiagnose nach Anpassung prüfen.
AP2Support, AP3Combat/Defense/Rework, AP4AdvancedCombat/TimeAndPawns, AP5Activity/Control/Splinter und Transmutation verwenden vielfach native PsycastAreaEffect-Flecks. Diese sind von statischen Weltobjekten zu unterscheiden. Neue Level-Farb-Effekte (Laufspur, Auren, Schimmer, Impulse, Partikel) über kompatible native APIs oder eigene Effektgrafiken implementieren, ohne bestehende nicht genehmigte Wirkungen zu ändern. Weitere native Objekte (Pawns, Waffen, Erz, Feuer) behalten ihre echten Grafiken, sofern kein konkreter Bedarf besteht.
Die Weltgrafiken sind erst nach Produktion, Integration, technischer Prüfung und Spieltest fertig. Dieses Inventar ist keine Behauptung, dass bereits Assets erstellt wurden.

## Aktiver Katalog
Aus tatsächlichen AbilityDefs: L1 9, L2 9, L3 10, L4 10, L5 9, L6 9, L7 9, L8 8, L9 7, L10 5 = 85. Historische 87er-Listen nicht als aktive Liste verwenden.

## Freigaben und Arbeitsstand – 12.12.2026
Vier Temperaturkugeln und jeweils die zweite Einzelversion von Stachelfalle und Feuerprojektil sind vom Nutzer freigegeben. Sechs 256×256-RGBA-PNGs im Chat-Arbeitsarchiv AP14-Welttexturen-6.zip (ColdOrb, WarmOrb, FrostOrb, EmberOrb, PsychicTrap, FlameBolt). Noch nicht im Git-Texturverzeichnis integriert. Feuerprojektil bei Integration auf native Rotationskonvention prüfen; Level-Blau der psychischen Begleiteffekte separat umsetzen. Nächste Motive: Skip-Schirm und Anflug des Weltraumschrotts. Landende Trümmer verwenden native ShipChunk-Grafik. Der Quellcode für 5–6 native 2×2-Raumschifftrümmer nach Einschlag wurde in 6a2526160fb1b0e64d1b0b897ff1e01547cb7a26 ergänzt. Nur freie begehbare Flächen innerhalb von 12 Feldern; bei Platzmangel weniger Teile und Logwarnung. Seltene Archotech-/Exoschreiter-Beute bleibt offen, bis Defs und Wahrscheinlichkeit verifiziert sind. Bisheriger Schaden unverändert; globale Fraktionsfilter-Überarbeitung noch offen. Keine Kompilierungs- oder Spielabnahme dieser Änderung.

## Gesamtes Grafikpaket – vorbereiteter Arbeitsstand
Nutzer hat die gemeinsame Umsetzung aller 15 Grafik-Konzepte freigegeben; keine separate Motivfreigabe pro Objekt mehr nötig. In diesem Durchgang wurde AP14-Weltgrafiken-Gesamt.zip im Chat erstellt und geprüft: SHA256 5b408a6065a5f5cf5a4cefb2866b3188f92974ec4fa1861efc293eade2bfb9d6. Enthält 15 Haupttexturen (2 × 128, 11 × 256, 2 × 512 px), 11 neutrale RGBA-Effektmasken (Aura, EnergyRing, Shockwave, ImpactFlash, Spark, FrostParticle, Shard, Trail, FlameMask, PortalSwirl, ShieldField), 7 vorbereitete ThingDef-XML-Dateien aus Build 291, Manifest und README. Alle PNGs quadratisch und mit Alphakanal; alle 15 Def-Zuordnungen und ZIP-Integrität geprüft. Neuer roter Zeitriss, goldener Kataklysmus-Anflugkörper, grüner Splitter und türkis-goldener Neuroformer aus freigestelltem 2×2-Spritebogen. Andere Motive aus ausgewählten bestehenden Vorlagen technisch zugeschnitten/aufbereitet. Beschriftete Übersichten nicht verwendet.
Einschränkungen: einige Haupttexturen enthalten weiterhin fest gemalte Energielinien; Stachelfalle noch mit Sockel; Kataklysmus mit fest gemaltem Schweif. Separate Effektmasken sind noch keine Laufzeit-Animation. Die Grafikdateien und XML-Vorbereitung sind im Chat-ZIP, noch nicht im Git-Repository integriert. Keine Änderung der Zaubermechanik, keine neue DLL, kein Build oder Spieltest in diesem Schritt. Nächste Aufgaben: Grafikdateien in Entwicklungsbranch übernehmen, XML-Pfade ohne alte Tönung einbinden, Animationen und Feldradien programmieren, Ressourcenbindung prüfen, genehmigte Wirkungen und Fraktionsregeln vervollständigen, GitHub-Build und Prüfung. Keine Änderung der 85 Gizmos.

## Build 292 – Integration der Weltgrafiken und erster Animationsteststand
Quellcommit 0c79b6374d69944c304beccab9719d4c585d3d7f, GitHub Actions Run 49037033134, Job 150834230333: sämtliche statischen Prüfungen und .NET-10-Kompilierung erfolgreich. CI-Paket bewusst compile-only (keine externen PNGs im Git-Tree); tatsächliche Installations-ZIP wurde anschließend aus dem unveränderten CI-Paket und allen 26 PNGs des verfügbaren Grafikarchivs zusammengesetzt. Exakte SHA256 jeder Grafik in docs/AP14-WorldTexture-SHA256.txt. Die tatsächlich verfügbare Eingabe-ZIP AP14-Weltgrafiken-Gesamt.zip hat SHA256 eb84a355c90b64763470f34523953df8bcab249fb99135f1d73526d1b976f505; diese aktuelle geprüfte Prüfsumme ersetzt die frühere Angabe. Alle 26 Einzeldateien stimmen mit dem Git-Manifest überein.
- Installations-ZIP: Psycaster-Lvl-10-AP14-Weltgrafiken-B292.zip (173 Dateien), SHA256 da97fd915abeb6cdca9e99bded99955831af72e49e90775da22ff475a19ae92e.
- DLL SHA256 705f609ea0050905284f5ce192f0591af0b2e3dde5b79c0dbf68414634eaf239.
- Vollständiger kombinierter Quellstand: Psycaster-Lvl-10-AP14-B292-Quellstand-mit-Texturen.zip, SHA256 4ba5973d459c429434c5b64d6a8077a82a32fdd062412944efea2d72542b0cf7. Enthält exakten CI-Quellstand plus PNG-Overlay unter Textures/PCL10/World, keine lokalen proprietären DLLs; kein unverändertes Git-Archiv.
- Integritätsbericht AP14-B292-Pruefbericht.json. 15 neue ThingDef-Texturpfade, 11 visual comps, 15 Haupttexturen + 11 Masken, alle PNGs quadratische RGBA-Dateien. 85 aktive AbilityDefs und 85 ursprüngliche Gizmo-PNGs nach SHA256 identisch mit Build 291; AbilityDef-XMLs bytegleich. Keine fremden oder lokalen Spielordner geändert.
- Laufzeit-Code: PCL10_AP14WorldVisual.cs; PostDraw-Layer für Temperaturkugeln (Ring/Aura/Partikel), Falle, Skip-Schirm (echter Radius, Trefferreaktion), Portal, Gravitationsanker (Radius, Phase, Richtung), Zeitriss und Boss (Shield-Wert, InterceptRadius); begrenzte MapComponent-Einschlagseffekte bei Falle, Weltraumschrott, Gravitation und Kataklysmus. Level-Farben aus verbindlicher Palette; Elementpartikel bleiben natürlich. 5–6 native Schiffstrümmer aus früherem Branch-Commit enthalten. Keine neuen Wirkungswerte durch die Grafikänderungen.
- Offen: praktischer Spielstart/G01, Sichtbarkeit/Alpha/Shader/Rotation, Shader- und PostDraw-Kompatibilität mit Waylith, exakte sichtbare Feldgrenzen, Performance/Save-Load. Grundtexturen sind noch nicht vollständig in Einzelteile zerlegt: teils gemalte Effekte, Fallensockel, kein eigenständiger animierter Hauptkern-Schwebecode, separate Flugschweife und einige Effektmasken noch nicht verwendet. Weltgrafiken damit erster integrierter Teststand, keine endgültige visuelle Abnahme. Level-1-Wirkungsänderungen, Laufspuren/Heilaura usw., native Meteor-Erzgenerierung, seltene Schrottbeute und allgemeine Fraktionsfilter-Änderungen sind noch nicht umgesetzt. Git-Binary-Upload der Welt-PNGs aus der lokalen Arbeitsumgebung nicht verfügbar; deshalb Quellstand und Manifest im Git-Branch, vollständiger Source-/Installationsstand als Chat-ZIP. main unverändert.
