# AP11 – optionale KI-Kompatibilität

AI Can Use Psycasts (Metalocif, Paket `metalocif.aipsycasts`, Workshop 3474719878, Version 1.3) bleibt optional. Keine Fremd-DLL oder Fremd-Quelldatei wird mitgeliefert. Ohne aktivierte KI-Mod werden keine AP11-KI-Patches installiert. Harmony, Royalty, Biotech, VEF bleiben die einzigen Pflichtabhängigkeiten.

## 1.7-Analyse

Aus dem Nutzer-ZIP: `1.6/Source/AILogicPsycast.cs`, `Settings.cs`, `SettingsImplementer.cs`, `ModSettings.cs`, `1.6/Patches/PsycastsCanBeUsedByAi.xml`. Das XML erlaubt PsycastBase für KI; die Einstellungen haben Einzel-Checkboxen, eine Obergrenze sechs und eine Zeitstaffelung. Die Fremdmod nennt nur 1.5/1.6.
Die hochgeladene Assembly-CSharp.dll wurde direkt über ECMA-335-Metadaten/IL untersucht: `JobGiver_AIFightEnemy.GetAbilityJob` ist **statisch**, Rückgabe Job, Parameter (Pawn, Thing), Locals 0 List<Ability> und 4 int. Ein canTargetSelf-Feldload mit bedingter Verzweigung existiert. Die 1.6-Fremdmod lädt fälschlich arg1 (Thing) als Pawn. AP11 ersetzt ausschließlich den bekannten Fremdtranspiler zur Laufzeit und verwendet das geprüfte List-/Index-Lademuster, ohne den unpassenden Parameter. Bei unbekannter Methodensignatur/IL-Form werden keine riskanten Änderungen eingesetzt; Warnung im Log. Der fremde Mod-Ordner bleibt unverändert.

## KI-Regeln

Alle 85 IDs bleiben unverändert. AP11 verwendet eine konservative Positivliste; die individuellen Einstellungen der KI-Mod sind weiterhin maßgeblich. Alle nicht explizit freigegebenen eigenen Casts werden für NPC-Automatik gesperrt, insbesondere Wirtschaft/Spielermenüs, globale Wetter-/Weltaktionen, Gebäude-/Terrainzerstörung und ungetestete komplexe Interaktionen. Spieler bleiben unberührt. Direktangriffe nur gegen Feinde. Flächenangriffe nur bei mindestens zwei stehenden Feinden und keinem nichtfeindlichen Pawn im dokumentierten Radius. Feuer kann dennoch außerhalb der ursprünglichen Wirkung wandern. Heilung auf verwundete eigene Fraktion, Hämostase bei Blutung; Schilde/Geschwindigkeit bei naher Bedrohung, keine Duplikate oder Herabstufung. Gruppenheilung/Schutz bei mindestens zwei geeigneten Verbündeten. Temperaturkugeln nur in geschlossenen feindbesetzten Räumen ohne nichtfeindliche Pawns, kein zweiter Offensiv-Orb im selben Raum. Phasing nur auf sich selbst bei nahem Feind ohne Sichtlinie, keine garantierte Wegfindungsstrategie. Native CanCast-, Ziel-, Treffer- und Job-Checks werden nicht umgangen. Bei fehlendem Standardjob sucht die KI zusätzliche geeignete Ziele.
Komplexe Casts wie Perfekter Skip, Mind Control, Reverse Time, Portal, Multicast, Cataclysm und weitere bleiben automatisch gesperrt. Diese erste KI-Integration deckt nicht alle 85 aktiven Casts offensiv ab.

## Höhere Gegnerlevel

Eigene Mod-Einstellung erlaubt seltene Level 7–10, nur für neu generierte feindliche Level-6-Psycaster und nur wenn die Fremdmod auf Maximum 6 eingestellt ist. Je zusätzlicher Stufe 20% Fortsetzungswahrscheinlichkeit, also 20%, 4%, 0,8%, 0,16% bedingt auf vorhandenen L6-Pawn, zusätzlich abhängig von Wachstumsdauer und mindestens einer aktivierten geeigneten Fähigkeit der jeweiligen Stufe. Die Option kann separat ausgeschaltet werden. Keine Änderung von Spieler-Psylink, kostenloser Auswahl oder AP10-Handel. Keine zusätzliche Initialisierung der Psyfocus-Ressourcen, keine Änderung der bisherigen Kosten. 

## Ingame-Abnahme offen

Mit/ohne KI-Mod starten; Log auf Harmony-/Def-Fehler prüfen. Jeweils deaktivierte/aktivierte Einzelcasts, direkte Feindziele, Flächen mit Verbündeten, Heilung, Buff-Duplikate, Phasing bei blockierter Sichtlinie, Raumtemperatur und Gruppenlevel 7–10 prüfen. Fremdmod ist nicht offiziell für 1.7 ausgewiesen; weitere Laufzeitfehler außerhalb des überprüften Transpilers sind möglich. Die statische Prüfung und Kompilierung ersetzen keinen Ingame-Test.
