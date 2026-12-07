# Implementierungsplan: erste vollständige spielbare Version (RimWorld 1.7)

**Historischer Plan vom 07.12.2026. Aktueller Entwicklungsstand: [AP1](Arbeitspaket-1.md), [AP2](Arbeitspaket-2.md), [AP3](Arbeitspaket-3.md), [AP4](Arbeitspaket-4.md), [AP5](Arbeitspaket-5.md). GitHub-Quellcode mit 87 AbilityDefs und eigenem Archotech-Splinter vorhanden; Spieltest fehlt.**

**Stand: 07.12.2026 · Phase: Konzeption.** Dieses Dokument ist ein Entwicklungs- und Abnahmeplan. Ein vollständiger Build existiert **noch nicht**. Die Planung schließt alle **87** in [Zauberplanung.md](Zauberplanung.md) definierten Psycasts ein; **kein** Zauber darf in der ersten vollständigen Veröffentlichung ein funktionsloser Platzhalter sein.

## 0. Ziel und Quellen

- **Zielplattform:** RimWorld **1.7**, macOS Apple M3 und andere unterstützte Desktop-Plattformen; **Royalty** erforderlich, **Harmony** nur soweit für Eingriffe erforderlich.
- **Mod-Ordner bleibt dauerhaft** `Psycaster-Lvl-10` (Vorschlag für den ersten veröffentlichten Ordnernamen); eigene stabile `packageId` und DefNames von Anfang an festlegen.
- Vollständige **freie Psycast-Wahl**, **Level 1–10**, **Archotech-Transzendenz** ab Level 7, **alle 87 Psycasts**, neue **Archotech-Splinter-Bossmechanik**, Grafiken, deutsche/englische Kurzbeschreibungen, Steam-Workshop-Metadaten und installierbare ZIP.
- Quellarchiv `Psycast-Referenzmods(1).zip` enthält den Mod Cooler Psycasts **2.8.7.6, Workshop-ID 3285538682**, mit XML und C# der **1.6**-Version. `CoolerPsycastsTweaks.zip` enthält neuere DLL/XML-Anpassungen (v5–v8), **ohne neue C#-Quellen**. Weiteres Material: ältere Tweaks-Quellen auf GitHub, Spiel-DLLs und Mac-Archiv.
- Das hochgeladene `Archiv.zip` enthält `Version.txt` = **1.6.4871 rev595**, `ModsConfig.xml` = **1.6.4871 rev597**. Dies belegt **noch keine** erfolgreiche 1.7-Laufzeit. Separat vorhandene `Assembly-CSharp.dll`, `Waylith.dll`, `UnityStubs.dll` sind zugänglich, ihre genau passende 1.7-Buildversion muss vor Kompilierung geprüft werden.
- **RimWorld 1.7 nutzt Waylith statt Unity.** C#/Harmony-/Rendering-API und Assets auf 1.7 anhand aktueller Referenzen prüfen. Nicht pauschal Unity-1.6-Code als 1.7-kompatibel markieren.

## 1. Fester Leistungsumfang: 87 spielbare Fähigkeiten

| Level | Anzahl | Schwerpunkte |
|---|---:|---|
| 1 | 9 | Wärme-/Kältekugel, Ignite, Blutstillung, Fate Weaving, Tempo I, Healing I, Despair, Steinblöcke |
| 2 | 10 | Flammenschuss, Guidance, Psychic Calm, Beast Bond, Chemfuelskip, Distortion, Regen, Fallen, Löschen, Einzel-Stun |
| 3 | 10 | Tempo II, Schilde, Frostbite, Thermal Shock, Mass Burden, Stun Pulse, Reparatur, Arbeit I |
| 4 | 10 | Gruppen-Fate-Weaving, Awaken, Heilung II, Weltraumschrott, Rüstungsbruch, Akkuladung, Timeshunt, Skipscreen, Mass Stun, Strip |
| 5 | 12 | Potential Unleashed, Arbeit II, Illusion, Phase, Skipblade, Execute, Feedback, Echo, Extend, Embed, Jitterskip, Wohnkomfort |
| 6 | 10 | Tempo III, Deep Regeneration, Perfect Skip, Skiprifle, Organ Skip, Firestorm, Mass Reflect, Psychic Healing, Healing Bloom, Fertility Skip (?) |
| 7 | 8 | Learn, Meteor, Portal, Healing Bloom transzendent, Graftskip, Skill Drain, Entomb, Despair Pulse |
| 8 | 8 | Gamma Ray, Gravity Pulse, Reverse Gravity, Entropic Focus, Multicast, psychische Barriere, volle Bedürfnisse, Schild II |
| 9 | 7 | Mind Control, Reverse Time, Annihilate, große Heilung, Resurrect, Fern-Execution, Archofeuerstrahl |
| 10 | 3 | Unmake, Archotech-Kataklysmus, Transzendente Kausalität |
| **Summe** | **87** | Jeder Cast mit tatsächlich überprüfbarer Wirkung |

Das **genaue Verhalten und die bisherigen vorgeschlagenen Zahlen** stehen in [Zauberplanung.md](Zauberplanung.md). Mindestens **Organ Skip**, das noch unklare **Fertility/Fatality Skip**, **Illusion**, die **zwei Level-10-Vorschläge** und einzelne Schild-/AoE-Werte benötigen eine endgültige inhaltliche Festlegung, bevor sie als fertig gelten. **Auswahl/Tooltip darf nicht vom tatsächlichen Code abweichen.**

### Besonderer Fixpunkt: Geschwindigkeit III (Level 6)

- **Bewegung +300 %** = vierfache Grundgeschwindigkeit.
- **Angriffstempo +150 %**, **Fernkampf-Zieltempo +150 %**.
- **Nahkampf-Abklingtempo +150 %**: effektive Wartezeit von Angriffen auf **40 %** der ursprünglichen Zeit senken, nicht die Cooldown-Dauer erhöhen. Doppelzählung mit allgemeinem Angriffstempo vermeiden.
- **Terrainbedingte Bewegungsmali um 50 % reduzieren**: nicht alle Terrain-Kosten halbieren, sondern nur den aufschlagenden Malus.
- **Dauer 48 Spielstunden = 2 Spieltage**, **Ziel ein Pawn**.
- Wirkungswerte durch Lauf-, Fernkampf- und Nahkampftests verifizieren, auch nach Save/Load.

## 2. Leveln, freie Auswahl und Transzendenz

1. Lv. 1–6 normale Psylink-Neuroformer, ab Lv. 7–10 **transzendierte** Neuroformer.
2. Lv.-6-Psycaster kann einen normalen Neuroformer durch einen **sichtbaren Arbeitsvorgang mit Neuralhitze** in einen transzendierten Neuroformer umwandeln; Referenz: `CompTranscendable.cs`, `JobDriver_Transcend.cs`, `PsychicAmplifierPatch.xml`.
3. Standard-Neuroformer können über Lv. 6 hinaus **nicht** leveln; Transzendenz und Aufstieg auf Lv. 10 müssen savegamefest sein.
4. Bei jedem Aufstieg eine **verlässliche Auswahl** statt Zufall: nur für den neuen Level berechtigte, noch unbekannte Psycasts; die Anzahl der Wahlmöglichkeiten / Nachlernmechanik vor Implementierung endgültig festlegen.
5. Level 7–10 dürfen keine kostenlosen Zufallszauber erhalten, wenn die freie Auswahl aktiv ist; keine Verdopplung von Psycasts bei wiederholter Verwendung oder Neu-Laden.

## 3. Archotech Splinter – eigenständiger Endgame-Boss

**Bestätigte Quelle:** Original-Cooler-Psycasts-1.6-C# in `3285538682/1.6/Source/`:
- `CompAbilityEffect_CauseArchotechActivity.cs`: bestimmte hochstufige Casts erhöhen die **kartenlokale Archotech-Aktivität** durch einen pro Cast festgelegten `activityOffset`, sofern noch besondere Archotech-Fähigkeiten freischaltbar sind.
- `MapComponent_ArchotechActivity.cs`: wenn **Aktivität > 3.000**, nach Event-Vorlauf **6.000 Ticks**; Abklingzeit zwischen Ereignissen mindestens **120.000 Ticks**, geeigneter freier Kolonist mit Psylink **>6**, Sensitivität >0 und ohne Brand erforderlich; Original deaktiviert den Boss bei aktivem **Combat Extended**.
- `LoadFolders/CE Inactive/Defs/ArchotechSplinter.xml`: Boss-Def (ausdrücklich **nur ohne CE geladen**), mit starken Schilden und kontrolliertem Psycaster.
- `CompArchotechInterceptor.cs`: beim **Sieg** wird im Original **ein zufälliger noch unbekannter Archotech-Psycast** vergeben; bei erfolglosem Kampf/Abzug erhält der kontrollierte Pawn ein **Archotech Brand** und Psychic Shock. Der Boss verschwindet nach **12.000 Ticks**, falls nicht besiegt.

**Unser Vorgehen:**
1. **Boss ausdrücklich in den Umfang aufnehmen**, eigenes Thing/Pawn, KI, Darstellung, Angriff, Schild, Kontrolle, Warnungen und Abschluss.
2. Zähler und Spawn auf Karten/Savegame-Ebene persistent halten; keine Mehrfachspawns, kein Fehler bei Kartenwechsel oder Tod des Ziel-Pawns; Stärke/Konfigurierbarkeit festlegen.
3. **Nicht blind die Belohnung des Originals übernehmen:** Alle 87 Hauptzauber sollen über freie Levelauswahl verfügbar sein. Als **Vorschlag** erhält der Spieler stattdessen eine **separate Archotech-Belohnung** (z. B. einmaliger besonderer Resonanzbonus oder besonderer Archotech-Lerngegenstand); genauer Effekt **noch offen**, sollte keine doppelt gelernte Standardfähigkeit sein.
4. Konfigurierbare Ereignisintensität, Warnung vor Auftreten, übersichtliche Anzeige der Aktivität im Debug/Info-Bereich; Test inklusive **Combat Extended**, wenigstens klare Inkompatibilitäts- oder Deaktivierungsmeldung.
5. Richtlinien/Rechte prüfen: für Workshop **eigene 1.7-Implementierung und eigene oder zulässigerweise verwendete Grafiken**, keine ungeprüfte Übernahme fremder DLLs/Grafiken.

## 4. Architektur

```text
Psycaster-Lvl-10/
  About/About.xml, Preview.png
  1.7/Defs/AbilityDefs/           # 87 AbilityDefs und Def-Erweiterungen
  1.7/Defs/Hediffs/               # Buffs, Wunden, Schutz, Stun, Sickness
  1.7/Defs/ThingDefs/             # Kugeln, Neuroformer, Waffen, Splinter
  1.7/Defs/JobDefs/               # Umwandlungsarbeiten
  1.7/Source/                     # C# Quellen und Projekt
  1.7/Assemblies/                 # Build-Ergebnis, im ZIP ausgeliefert
  Textures/                       # Eigene Psycast-Icons und VFX
  Languages/German/               # Ingame-Namen, Kurztexte, Einstellungen
  Languages/English/              # Englische Fallback-Übersetzung
  .github/workflows/              # Prüfungen, Kompilierung, Release-ZIP
  docs/                            # Verhalten, Testkatalog, Changelog
```

- Für alle Fähigkeiten zentral registrierte, **getrennt testbare** Wirkungsbausteine: Buffs/Hediffs; direkte und Flächenschäden; Schutz-/Reflektionslogik; Teleportation; Zielmenüs; Map-/Room-Effekte; Skill-/Bedürfnis-Effekte; Boss-KI.
- **Persistenz:** ablaufende Effekte, Abklingzeiten, beschworene Objekte, Portalpaare, Timeshunt-Ausblendung, Zauberauswahl, Splinter-Aktivität und -Begegnungen speichern/laden.
- **RimWorld 1.7:** Build mit verifizierten 1.7-Referenzassemblies und passender Harmony-Version. Keine 1.6-Unity-/C#-Schnittstelle ungeprüft verwenden.
- **Abhängigkeiten:** Royalty nötig. Biotech-/andere DLC-Funktionen optional und sauber abgegrenzt. Drittanbieter-Cooler/Sleepy's/LukaMoria nicht als **Pflichtmods** vorsehen.
- **Grafiken/Sprachdateien:** Jede der 87 Fähigkeiten hat eindeutigen Namen, eindeutiges Icon, prägnanten Tooltip mit Wirkungsdauer, Fläche, Kosten, Cooldown, Zieleinschränkungen und einer Cast-/Wirkungsanzeige. Bei ähnlichen Stufen eindeutig verschiedene Symbole/Farbcodierung.
- **Mod-Ordner und PackageId nie zwischen Releases ändern**; Nutzer installiert durch Entpacken, ohne Originaldateien zu verändern.

## 5. Arbeitsabschnitte – eine vollständige erste Veröffentlichung

**A. Verifikation und Design-Freeze**
- Version und 1.7-Tauglichkeit aller Referenz-DLLs prüfen, APIs/Buildumgebung bestimmen.
- Jeden Eintrag der 87-Fähigkeitenliste als `fest / vorläufig / unklar` kennzeichnen.
- Restfragen zu Namen, Icons, Psyfokus/Hitze/Cooldowns, Zielauswahl und Rechteklärung abschließen.
- Exakte Kombinationen von `Psycaster-Lvl-10`, existierenden Psycast-Mods, Royalty/Biotech/CE festlegen.

**B. Basis-Framework**
- Eigene 1.7-Mod, Projektdatei und CI; GitHub Actions kompiliert und legt `Psycaster-Lvl-10.zip` als Artefakt ab.
- Psylink 1–10, Neuroformer-Umwandlung, freie Auswahl, Pflicht-UI, save-safe Persistenz.
- Automatische XML-/Def-Verifikation, keine duplizierten DefNames, keine XML-Patchfehler.

**C. Alle 87 Fähigkeiten**
- Implementierung der 61 normalen Fähigkeiten (Lv. 1–6) und 26 transzendierten (Lv. 7–10) anhand des Katalogs.
- Neuere bekannte Tweaks als Zielreferenz: **Gamma Ray 90**, **Gravity Pulse Radius 14, Einzug 14, dreimal 30 Schaden und Stun**, **Learn 10.000 Basis-XP**, **Perfect Skip mit Drehvorschau**, **Reverse Time/Unmake**, Mind Control, Timeshunt usw.
- Alle Fähigkeitsaktionen mit **wirksamem Ergebnis**, Ablauf, Kosten, VFX, ggf. Projektilen/Animation und zutreffender deutscher/englischer Erklärung.
- Keine Fähigkeit im auswählbaren Pool, deren Effekte, Zielauswahl oder Bedingungen nicht funktionieren.

**D. Archotech-Splinter-Ereignis**
- Aktivitätsaufbau, Trigger, Gegnertyp, Bosskontrolle, eigener Bosskampf, Belohnung, gescheiterte Begegnung und Statusanzeigen.
- KI-/Pfadfindungs-/Save-/Mehrkarten-Tests, Möglichkeit zur Aktivierung per Test-Debug-Action.

**E. Qualitätssicherung und Veröffentlichung**
- **Für jeden der 87 Psycasts:** Auswahl, Aktivierung, gültige und ungültige Ziele, sichtbar wirksamer Effekt, exakte Zahlen, Cooldown/Psyfokus/Neuralhitze, Ablauf und Save/Load.
- Dauerhafte Buffs/Kugeln und Portale mit Spielzeit, Raumänderung und Kartewechsel testen.
- Schadens-/Schildeffekte gegen gepanzerte Ziele, Mechs, Resistenz, freundliche Ziele und andere Combat-Mods testen.
- Zusätzlich Test von **Laden alter Spielstände**, neuer Kolonie, mehreren Psycastern, Neuroformer-Aufstiegen 6→7→10, Archotech-Splinter-Boss, Speichern während eines Ereignisses.
- Auf Mac Apple M3 RimWorld 1.7 tatsächlich im Spiel testen: **C#-Build alleine ist kein Laufzeit-Test**.
- Nur wenn alle Abnahmekriterien erfüllt: **Version 1.0, GitHub Release, Workshop-fertige ZIP mit unverändertem Mod-Ordnernamen**.

## 6. Status und offene Punkte

| Punkt | Stand |
|---|---|
| GitHub-Repository und Katalog der 87 Psycasts | **Vorhanden / dokumentiert** |
| Neuere ZIP-Anpassungen und 1.6-C#-Referenz für Splinter | **Zugriff geprüft** |
| Aktuelles 1.7-Grundgerüst / Build | **Fehlt** |
| 87 Fähigkeiten als eigenständige 1.7-Casts | **Fehlen** |
| Splinter als eigenständiges 1.7-Boss-Event | **Fehlt** |
| Icons/Namen und Balancing vollständig beschlossen | **Teilweise offen** |
| Spieltests 1.7 / fertiges ZIP | **Fehlen** |

**Bewusst keine Teilversion als „fertige Mod“ bezeichnen.** Interne Builds können schrittweise entstehen, die erste öffentliche Version benötigt alle Fähigkeiten und das Endgame-System.

## Quellen

- Nutzerarchive: `Psycast-Referenzmods(1).zip`, `CoolerPsycastsTweaks.zip`, `Archiv.zip`, `ModsConfig.xml`, einzelne DLLs; konkrete Versionen siehe oben.
- [Vorherige Zauberplanung](Zauberplanung.md) und [Importierte Anpassungen](Importierte-Anpassungen.md).
- [Cooler Psycasts Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3285538682): Beschreibung der Archotech-Splinter-Mechanik.
- [RimWorld 1.7 Release](https://steamdb.info/patchnotes/27117547/), erschienen 03.12.2026: Engine-Wechsel Waylith.
