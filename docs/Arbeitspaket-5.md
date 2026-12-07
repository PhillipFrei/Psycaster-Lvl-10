# Arbeitspaket 5 – Archotech Splinter (RimWorld 1.7)

**Stand: 07.12.2026 · AP5-Code im Repository.** Der Archotech-Splinter-Boss ist als eigenes, bekämpfbares Archotech-Objekt mit Kartenzähler, Warnung, Statusanzeige, Angriffen, Kontrolle eines Psycasters, Belohnung und Escape-Folge angelegt. **RimWorld-Laufzeittests, Def-Ladeprüfung und Balancing fehlen noch.** Eine bestandene GitHub-CI-Kompilierung ist kein Gameplaynachweis.

## Auslöser

Die Aktivität wird **pro Karte** durch **erfolgreich gewirkte eigene Psycasts der Level 7–10** aufgebaut. Als Ausgangswert ergeben Level 7/8/9/10 je **100/125/150/175 Punkte**, multipliziert mit einem einstellbaren Aktivitätsfaktor zwischen 0,25 und 3,00.

- Nur eigene `PCL10_`-Psycasts eines spielereigenen Kolonisten zählen, nicht bloß das Anwählen oder Fehlversuche.
- Langsamer Abbau der Aktivität: **0,001 Punkte pro Tick**.
- Überschreitet die Kartenaktivität **3.000 Punkte**, werden Voraussetzungen geprüft. Bei erfüllten Bedingungen erscheint eine Warnung, danach dauert es **6.000 Ticks** bis zum Spawn.
- Mindestens **120.000 Ticks** zwischen Boss-Begegnungen pro Karte.
- Voraussetzung: Ein lebender, auf der Karte befindlicher, nicht kampfunfähiger Kolonist mit **Psylink-Level mindestens 7** und psychischer Sensitivität über 0, ohne Archotech-Brandmal.
- Kein Boss bei aktivem **Combat Extended**, bis CE-Kompatibilität geprüft wurde. Die anderen Psycasts werden dadurch nicht deaktiviert.
- Boss-Aktivität, Event-Vorlauf, Bossreferenz, letztes Ereignis und Ergebniszähler werden im Spielstand gespeichert. Es darf maximal ein Splinter pro Karte gleichzeitig aktiv sein.

## Der neue Archotech Splinter

Unser Boss ist **ein eigenständiger stationärer, zerstörbarer Archotech-Kern** mit eigener Angriffskomponente und vorläufiger Vanilla-Grafik. Er ist **nicht** das unveränderte Pawn-/3D-Gyroskop-Modell aus Cooler Psycasts. Das endgültige Modell bzw. die Boss-Animation ist in **AP6** vorgesehen.

| Eigenschaft | Programmierter Startwert |
|---|---|
| Kern-Trefferpunkte | 2.200 |
| Psionischer Schild | 1.000 |
| Schildregeneration | +18 alle 120 Ticks, wenn mindestens 1.800 Ticks ohne Schildtreffer |
| Projektilinterzeption | Radius 6; feindliche Projektile werden zu ihrem Werfer zurückgelenkt; 5 Schildpunkte je Reflexion |
| Angriffstakt | alle 360 Ticks |
| Angriffsmuster | Gravitationsstoß mit 19 Quetschschaden und Verschiebung, kurze Betäubung, 16 Brandschaden plus Feuer, psychische Verzweiflung |
| Maximale Begegnungsdauer | 12.000 Ticks; danach Rückzug |
| Verhalten bei CE | Ereignis deaktiviert, Warnung bei aktiver Mod |
| Sichtbarkeit | auswählbarer Boss, Schildstatus/Restzeit/Kontrollziel im Inspektionsbereich |

### Kontrollierter Psycaster

Bei Bossbeginn wird ein geeigneter Kolonist zum Avatar des Splinters. Ist noch mindestens ein zweiter Kolonist verfügbar, wird ein eigener feindlicher Mentalzustand aktiviert. Er lässt den Pawn verfügbare bekannte offensive Psycasts (beispielsweise Gamma Ray, Gravity Pulse oder Despair Pulse) gegen andere Kolonisten richten und setzt bei fehlender geeigneter Fähigkeit einen schwächeren psychischen Angriff ein. Diese Kontrolle wird nach Sieg/Rückzug aufgehoben. Der Avatar hat einen temporären Zustand, der einen Großteil seiner erlittenen Gewaltschäden auf den Splinter-Schild umleitet.

**Schutz vor einem Colony-Loss:** Bei einer Kolonie mit nur einem verfügbaren Kolonisten wird dieser nicht unkommandierbar gemacht; der Boss greift ihn weiterhin an. Falls das ursprüngliche Modell eine ausnahmslose Besessenheit eines Einzelkolonisten vorsieht, ist diese vorsätzliche Sicherheitsabweichung zu berücksichtigen.

## Sieg und Rückzug

- **Sieg:** Boss zerstört, kontrollierter Pawn wird freigegeben, **dauerhafte Archotech-Resonanz**: +15 Neuralhitze-Kapazität und +25 % Neuralhitze-Erholung. Die Belohnung wird nicht gestapelt und vergibt keinen zufälligen, bereits in der freien Auswahl angebotenen Psycast.
- **Rückzug (nach 12.000 Ticks oder Bossverlust ohne Sieg):** kontrollierter Pawn wird freigegeben und erhält ein **dauerhaftes Brandmal** mit −1,0 psychischer Sensitivität sowie `PsychicShock`, soweit der Vanilla-Status verfügbar ist. Gebrandmarkte Pawns werden nicht erneut als Avatar ausgewählt.
- Spielweites Zählerpaar `wins/losses` wird für Debugging und spätere Statistik persistent gehalten.
- Der **Neuroformer-Umwandlungsprozess aus AP1** bleibt unabhängig vom Splinter; der Boss ist kein Pflichtmaterial für Level 7–10.

## Einstellungen und Entwicklerwerkzeuge

RimWorld → **Optionen → Mod-Einstellungen → Psycaster Level 1–10**:

- Boss-Begegnungen ein-/ausschalten.
- Archotech-Aktivitätsfaktor (0,25 bis 3,00) einstellen.
- CE-Status wird beschrieben, CE deaktiviert Boss-Ereignisse unabhängig von der Intensität.

Bei Auswahl eines eigenen Level-7-Psycasters ist ein Gizmo zur Anzeige der aktuellen Archotech-Aktivität vorhanden. Im Entwicklermodus stehen zusätzliche Gizmos für das manuelle Auslösen und Zurücksetzen des Ereignisses bereit sowie direkt am Boss Aktionen für Sieg und Rückzug.

## Quelldateien

- `1.7/Source/PCL10_AP5Activity.cs`: eigene registrierte Kartenaktivität, Harmony-Hook für erfolgreich gewirkte Level-7–10-Psycasts, Warnung, Cooldown, Spawn, CE-Sperre, Gizmos, Siege/Niederlagen.
- `1.7/Source/PCL10_AP5Splinter.cs`: Boss-Schild, Projektilinterzeption, vier Angriffe, Avatar-Schutz, Auflösung und Belohnung.
- `1.7/Source/PCL10_AP5Control.cs`: eigene begrenzte mentale Kontrolle und feindliche Psycast-Nutzung.
- `1.7/Source/PsycasterLevel10Mod.cs`: anpassbare, gespeicherte Mod-Einstellungen.
- `1.7/Defs/ThingDefs/PCL10_AP5Splinter.xml`: eigener Bosskern.
- `1.7/Defs/HediffDefs/PCL10_AP5SplinterHediffs.xml`: Archotech-Resonanz, Brandmal, temporärer Avatar.
- `1.7/Defs/MentalStateDefs/PCL10_AP5Control.xml`: kontrollierter Mentalzustand.
- `Languages/English/Keyed/PCL10_AP5.xml`, `Languages/German/Keyed/PCL10_AP5.xml`: Event-, Menü- und Status-Texte.
- `Languages/German/DefInjected/...`: deutsche Boss-, Hediff- und Kontrolltexte.
- `scripts/check_ap5.py`: prüft XML-Zuordnung, Bosswerte, alle 87 bestehenden Zauber, Auslöser und beide Sprachen.

## Gegenüber der Originalreferenz

Die Originalquellen in `Psycast-Referenzmods(1).zip` (Cooler Psycasts 1.6, Workshop-ID 3285538682) verwenden `CompAbilityEffect_CauseArchotechActivity.cs`, `MapComponent_ArchotechActivity.cs`, `CompArchotechInterceptor.cs`, `MentalState_ArchotechControlled.cs` und `LoadFolders/CE Inactive/Defs/ArchotechSplinter.xml`. Bestätigte Eckwerte: Schwelle >3000, Vorlauf 6000, Mindestabstand 120000, Ereignislänge 12000 Ticks, Level >6, kein CE, Avatar mit Kampffähigkeiten.

**Unterschiede:** unabhängiger eigener stationärer Bosskern statt kopierter Pawn-/3D-Textur, eigene Balancestartwerte und eigene permanente Resonanzbelohnung statt eines neuen zufälligen Archotech-Psycasts (damit freie Psycast-Auswahl nicht umgangen wird). Es wurden keine fremden Workshop-DLLs oder Grafiken in unsere Mod übernommen.

## Tests vor Freigabe

- [ ] Sicherstellen, dass RimWorld 1.7 **sämtliche AP5-Defs tatsächlich lädt** und Harmony-Hooks ohne Exceptions anspringen.
- [ ] Level 6 verursacht keine Aktivität; erfolgreiche Casts 7–10 erhöhen genau den vorgesehenen Wert, Fehlversuche nicht.
- [ ] Schwelle, Warnung, 6000-Tick-Verzögerung, 120000-Tick-Cooldown, mehrere Maps und Save/Load während Warnung/Bosskampf.
- [ ] Boss bei regulärem Schaden / Projektilen besiegen; Schildabbau, Restschaden, Shield-Regeneration, Reflection und HP-Anzeige.
- [ ] Kontrollierter Psycaster: passender Mentalzustand, aggressive Fähigkeiten, beendeter Zustand, keine bleibenden Quests/Jobs nach Sieg.
- [ ] Ein-Kolonisten-Kolonie, Todesfall des Avatars, verlassen der Karte, Gefangennahme, Mod-Konflikte.
- [ ] Sieg: genau eine dauerhafte Resonanz, kein doppelt gelernter Psycast. Flucht: Brandmal + Schock, kein zweiter Boss sofort.
- [ ] Mod-Einstellungen, CE-Inaktivität und Entwicklerbuttons.
- [ ] Performance: Projektil-Scan alle 60 Ticks, AI-Angriff alle 360 Ticks, 12.000-Tick-Lifetime.
- [ ] Apple M3/RimWorld 1.7 mit Royalty, Biotech, Harmony im Spiel testen.

**Status:** AP5 ist als eigener Programmcode angelegt; automatisierte Prüfungen und Build müssen erfolgreich sein, bevor das Paket als technisch gebaut gilt. Die endgültige **Version 1.0** erfordert noch AP6 (Grafiken), AP7 (Integration/Test) und die in AP4 dokumentierten Funktionsnacharbeiten.
