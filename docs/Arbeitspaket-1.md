# AP1 – Psylink 1–10, freie Auswahl und transzendierte Neuroformer

**Stand: 07.12.2026 · Technische Implementierung im Repository.**
**Abnahme:** C#-/XML-Build über GitHub Actions (RimWorld-1.7-Referenz `Krafs.Rimworld.Ref 1.7.5028`); tatsächlicher RimWorld-Laufzeittest bleibt ausstehend. Die Mod ist ausdrücklich **noch keine Version 1.0**.

## AP1: Welche Funktionen implementiert sind

| Funktion | Implementiert | Detail |
|---|---|---|
| Psylink-Level 1–10 | Ja, XML + Harmony | `PsychicAmplifier.maxSeverity=10`; Level 7–10 steigern Entropie-Maximum und -Erholung, MaxAbilityLevel-Limit wird angepasst. |
| Standard-Neuroformer bis Level 6 | Ja, XML + Harmony | Das Standard-Implantat erhält `maxSeverity=6`; reguläre Hochstufungen werden im Code bei Level 6 begrenzt, auch bei mehrfachem Level-Offset. |
| Transzendierter Neuroformer | Ja, XML | `PCL10_TranscendedNeuroformer` nutzt Vanilla-Psylink-Grafik und erhöht bei vorhandenem Psylink 6–9 je um ein Level, höchstens auf 10. |
| Umwandlung normal → transzendiert | Ja, eigene C#-Joblogik | Level-6+-Psycaster klickt auf normalen, **auf dem Boden** liegenden Neuroformer → `Neuroformer transzendieren`; Kanalisierung `18.000 Ticks` (7,2 Spielstunden); Arbeitsfortschritt wird auf dem Item gespeichert. |
| Frei wählen nach Levelaufstieg | Ja, C# + Harmony | **Ein** noch unbekannter Psycast des **neuen Levels**. Es werden auch Royalty-Psycasts angezeigt, solange sie die normale Psycast-Klasse verwenden. |
| Zufalls-Psycast statt Wunschzauber | Abfangen implementiert | Neu hinzugekommene zufällig vergebene Psycasts werden bei Hochstufung entfernt; bereits gelernte bleiben erhalten. |
| Abgebrochene Auswahl | Ja, Spielstandspeicherung | Das Auswahlrecht bleibt erhalten. Erneut wählen über einen Pawn-Gizmo; nach Neuladen ist die Auswahl weiterhin verfügbar. |
| Ereignisse mit mehreren Leveln | Ja, C# | Pro neu erworbener Stufe wird genau ein Auswahleintrag vorgemerkt. |
| Direkte Psylink-Änderungen | Ja, drei Patchpunkte | `PawnUtility.ChangePsylinkLevel`, `Hediff_Psylink.ChangeLevel`, `CompUseEffect_InstallImplant.DoEffect`. |
| Vollständige Zauberliste 87/87 | **Nein** | Bisher 4 XML-Psycasts aus Preview 0.1. Die weiteren 83 sind AP2–AP4. |
| Archotech-Splinter-Boss | **Nein** | AP5. Die Umwandlung benutzt vorerst die aus Cooler Psycasts bekannte **Archotech-Kanalisierungsmechanik durch einen Level-6-Psycaster** – **kein** physischer Archotech-Boss muss dafür vorhanden sein. |
| Grafiken / finale Tooltips | **Nein** | AP6. Vanilla-Textur beim Neuroformer wird wiederverwendet, keine fremden Grafiken im Repository. |

## Eigene Dateien

- `1.7/Source/PCL10_PsylinkChoice.cs`: Auswahl-Queue, Spielstandsdaten, Harmony-Patches, Auswahlmenü und Pawn-Gizmo.
- `1.7/Source/PCL10_Transmutation.cs`: transzendierbarer Standard-Neuroformer, speicherbarer Fortschritt, JobDriver.
- `1.7/Patches/PCL10_PsylinkStages.xml`: Psylink-Maximum, Basis-Neuroformer-Sperre, Level-7–10-Stufen.
- `1.7/Defs/ThingDefs/PCL10_TranscendedNeuroformer.xml`: Item mit bestehender Vanilla-Grafik.
- `1.7/Defs/JobDefs/PCL10_TransmutationJob.xml`: Umwandlungsauftrag.
- `1.7/Source/PsycasterLevel10Mod.cs`, `.csproj`, `About/About.xml`, GitHub-Action: Harmony-Abhängigkeit, Kompilierung, ZIP-Packaging.

## Annahmen im ersten AP1-Code

- **Genau ein neuer Psycast pro Levelaufstieg.** Spieler darf aus allen noch unbekannten Psycasts dieses Levels wählen.
- **Archotech-Transzendenz:** Ein vorhandener Level-6-Psycaster kanalisiert Archotech-Energie in einen normalen Neuroformer (gleiches Grundprinzip wie Cooler Psycasts). Der spätere Splinter-Boss aus AP5 wird **nicht** für die Umwandlung benötigt.
- Kein zusätzlicher Ressourcenverbrauch bei der Transzendenz außer Arbeitszeit (vorläufig); Psyfokus- und Neuralhitze-Kosten des Rituals später festlegen.
- Keine automatische rückwirkende Gratisvergabe für bereits vorhandene Level beim ersten Laden. Bereits gelernte Fähigkeiten gehen nicht verloren.
- Mod-Package-ID bleibt `phillipfrei.psycasterlvl10`, Mod-Ordner `Psycaster-Lvl-10`.
- Royalty und Harmony sind Laufzeitvoraussetzungen; alle alten Psycast-Mods sind optional, können aber durch paralleles Ändern der gleichen Spiellogik Konflikte verursachen. Vor dem endgültigen Test prüfen.

## Verbleibende Laufzeit-Tests (für spätere Gesamtintegration)

- [ ] Neuer Pawn Psylink 0 → 1, zufälliger Cast entfernt, Auswahlmenü angeboten.
- [ ] Neuroformer, Bestower und Anima-Ritual: identische freie Wahl, jeweils **einmal**.
- [ ] Normaler Neuroformer 5 → 6 erlaubt; 6 → 7 gesperrt; Mehrfachlevel-Offset kann nicht 6 überspringen.
- [ ] Umwandlung mit Level 6 auf Bodenneuroformer: Fortschritt, Unterbrechung, Save/Load, genau **ein** transzendiertes Item.
- [ ] Transzendierter Neuroformer steigert 6→7→8→9→10 und kann nicht über 10 steigern.
- [ ] Auswahl 7–10 bei vorhandenen Psycasts auf den Stufen; kein ungewollt zufälliger Cast.
- [ ] Freie Wahl abbrechen, speichern, laden, auf Pawn-Gizmo wiederholen.
- [ ] Abstieg / Psylink-Verlust: negative Leveländerungen weiterhin möglich.
- [ ] Nicht-Psycaster, bewegungsunfähiger/verbotsmarkierter Pawn, unzugängliches Item sowie gestapelte Neuroformer.
- [ ] Spielereigene Psycasts, Royalty und Biotech im realen RimWorld 1.7 testen, einschließlich Pawn-UI.
- [ ] Spielergebnisse und `Player.log` dokumentieren (nicht in öffentliche Mod-Ordner schreiben).

**Wichtig:** Build-Erfolg beweist nur API-/Syntaxkompatibilität mit der 1.7-Referenz; kein Spieltest ist bisher durchgeführt worden. Es wurde ausschließlich in GitHub geschrieben, nicht in deine freigegebenen lokalen RimWorld-Ordner.
