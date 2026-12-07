# Arbeitspaket 4 – letzte 27 Psycasts und AP3-Nacharbeiten

**Stand: 07.12.2026. Plattform: RimWorld 1.7.** Die **87/87** vorgesehenen Psycasts haben jetzt jeweils eine eigene AbilityDef mit einer zugeordneten tatsächlichen Effektkomponente. **Es handelt sich um einen kompilierbaren Entwicklungsstand, nicht um eine erfolgreich im Spiel getestete vollständige Version.** Die komplexen Funktionen unten haben teilweise weitere Abnahmearbeit.

## 27 neu hinzugekommene Fähigkeiten

| Level | Fähigkeit | Implementierter Code und verbleibende Punkte |
|---|---|---|
| 4 | Timeshunt | Betroffenen Pawn in einem speicherbaren ThingOwner zwischenlagern; nach 15.000 Ticks (= 6 h) nahe dem Startort zurückgeben. Save/Load, Mehrkarten und Tod vor der Rückkehr testen. |
| 5 | Illusion | Für sechs Stunden ein temporäres steuerbares Pawn-Abbild erschaffen; es verschwindet ohne Leiche. Visuelle 1:1-Ähnlichkeit und Quest-/Kolonisten-Nebenwirkungen noch offen. |
| 5 | Phase | Zielgerichteter Skip bis zu 18 Felder **durch Hindernisse**, ohne dauerhaftes Durch-Wände-Laufen. Noch nicht identisch mit längerem Phasing-Buff aus der ursprünglichen Planung. |
| 5 | Skipblade | Psionische Nahkampfwaffe aus dem Vanilla-Pool für 24 Stunden erschaffen; aufheben/ausrüsten ist möglich. Vorläufige Vanilla-Grafik. |
| 5 | Echo | Der nächste normale Projektilstart wird mit Rekursionssperre gespiegelt; überzählige Casts automatisch löschen. Geschosse anderer Kampfmods noch offen. |
| 5 | Extend | Verdoppelt beim nächsten geeigneten Psycast die erreichbare Distanz über einen caster-spezifischen Verb-Hook, ohne globale Def-Werte umzuschreiben. Test mit weiteren Verb-Typen nötig. |
| 5 | Embed Psycast | Der Zauberer wählt einen bekannten offensiven Psycast, der als sichtbare gespeicherte Falle beim Betreten ausgelöst wird. Muss nach Speichern/Laden und bei generischen Comp-Typen getestet werden. |
| 6 | Perfect Skip | Selektiert Pawn/Gebäude, danach Zielort; Gebäude erhalten vier auswählbare Drehungen. Einbauort wird einschließlich gedrehter Fläche auf Belegung geprüft. Noch **keine Q/E-Ghost-Vorschau** wie in der referenzierten erweiterten Variante. 50 % Psyfokus, 60.000 Ticks CD. |
| 6 | Skiprifle | Temporäre Fernkampfwaffe aus Vanilla-Pool für einen Tag, nach Ablauf entfernen. Endgültige eigene Psi-Waffe/Grafik steht aus. |
| 6 | Organ Skip | Stellt ausgewählte natürliche fehlende oder verletzte Organe wieder her; **Name/Funktion gemäß Nutzerreferenz weiterhin unbestätigt**. Derzeit keine Entnahme/Übertragung eines Organs zwischen Pawns. |
| 6 | Fertility Skip | Verdoppelt Fruchtbarkeit durch Biotech-Fertility-Stat für einen Tag. **Diktierter Name „Fatality Skip“ weiterhin unklar**. Biotech erforderlich. |
| 7 | Meteor | Eigener fliegender Meteorit (Skyfaller) mit verzögertem Einschlag und 110 Schaden in Radius 7. |
| 7 | Portal | Speichersichere Portalpaare, auch zwischen zwei **bereits geladenen** Karten; Pawns werden beim Betreten versetzt. Kein Teleport zu noch nicht generierten Weltkarten. |
| 7 | Graftskip | Verletzung einer gewählten Person auf einen **separat ausgewählten** feindlichen Pawn mit entsprechendem Körperteil übertragen, max. 10 Felder. |
| 7 | Skill Drain | −4 Shooting oder Melee 5.000 Ticks; Spieler wählt Skill. Beim Ablauf wird die Stufe zurückgegeben; +50 Prozentpunkte Psyfokus des Casters, 60.000 Ticks CD. |
| 7 | Entomb | Zeitlich begrenzte Wände um einen Feind bauen; eigene Cleanup-Liste im MapComponent, speicherbar. |
| 8 | Gamma Ray | 90 direkte Burn-Schadenspunkte, sehr hohe Armor Penetration – neuerer Referenzstand statt alter 30er-Werte. |
| 8 | Gravity Pulse | Radius 14, drei Schadensimpulse à 30, Durchdringung 10, jeweils 180 Ticks Stun und Bewegung Richtung Zentrum. Bewegung aktuell schrittweise per Position statt originalem Spezial-Flyer. |
| 8 | Reverse Gravity | Verzögerter Schwerkraftschock in Radius 6 mit 50 Quetschschaden und Stun. **Noch kein sichtbarer Pawn-Flug/Fall-Flyer**. |
| 8 | Multicast | Liste bekannter offensiver Psycasts; gewählten Zauber auf feindliche Pawns in Radius 6 über dessen eigene Effekt-Komponenten anwenden. Ziel-/Kosten-/KI-Grenzfälle offen. |
| 9 | Mind Control | Übernimmt die Fraktion eines Feinds 30.000 Ticks (12 h), speichert die ursprüngliche Fraktion und stellt sie wieder her. 60 % Fokus, 80 Hitze, 960.000 Ticks CD (16 Tage). |
| 9 | Reverse Time | Entfernt vorsätzlich **alle** Hediffs und stellt natürliche Körperteile wieder her; bionische Teile, Psylink, Mechlink gehen verloren. 420.000 Ticks CD (7 Tage). Nur auf gesicherten Saves testen. |
| 9 | Annihilate | Zerstört normale fremde Gebäude und wandelt zulässiges Gelände im Radius 5 in tiefes Wasser um; eigene Heimatzone, Pawns und bestimmte Spezialgebäude geschützt. Questgegenstände weiter prüfen. |
| 9 | Resurrect | Versucht echte Vanilla-Wiederbelebung über ResurrectionUtility an einem Corpse. Erkrankungen/Leichenstatus und DLCs prüfen. |
| 10 | Unmake | Deckt Rezept-/Baukosten nominal 100 % auf und erzeugt Materialien; Original verschwindet ohne zusätzliche Zerlege-Drops. Bei alternativen Rezeptzutaten nicht identisch mit historisch tatsächlich verbrauchten Mengen. 420.000 Ticks CD. |
| 10 | Archotech-Kataklysmus | Starker Himmelskörper-Einschlag, Gravitation und Feuerfeld, ein langer Cooldown. Provisorischer Nutzerwunschname. |
| 10 | Transzendente Kausalität | Verbündete innerhalb Radius 8 bekommen ein einmaliges Schadensabfang-Hediff für **wahrscheinlich tödliche** Treffer. Todesprognose ist heuristisch; noch keine mathematisch vollständige Schutzgarantie. |

## Nachgearbeitete Lücken aus AP3

| Thema | Änderung im Code | Abnahmehinweis |
|---|---|---|
| Flammenschuss | Eigenes echtes Bullet-Projektil, fliegt mit Geschwindigkeit 25 und verursacht beim Einschlag 18 Burn; Feuer am Treffpunkt. | Animationspfad und Projektilkollision unter 1.7 im Spiel prüfen. |
| Dart | Eigene Skyfaller-Definition und Skyfaller-Klasse, verzögerter Einschlag aus der Luft mit 55 Explosionsschaden im Radius 3. | Friendly Fire/Questschutz und Gebäudeschäden prüfen. |
| Chemfuelskip | Erzeugt 12 zeitbegrenzte, entflammbare Chemfuel-Felder statt 15 gestapelter Chemfuel-Einheiten; brennende Felder verursachen laufenden Schaden. | Feuerstart auf nicht brennbaren Böden prüfen, Massenfeuer und Ticklast. |
| Psychische Barriere | Prüft native direkte Verb_CastAbility/Psycast-Wirkungen zusätzlich zur eigenen Damage/Hediff-Interzeption. | Ein fremder Mod mit nichtstandardisiertem Cast-Verb oder Umwelteffekt kann sie weiter umgehen; **keine vollständige Kompatibilität garantiert**. |

## Neuer Quellcode

- 1.7/Source/PCL10_AP3Rework.cs: Projektil- und Skyfaller-Klassen, Chemfuel-Felder sowie breiterer Barrier-Hook.
- 1.7/Source/PCL10_AP4Effects.cs: exakte 27-Mode-Zuordnung.
- 1.7/Source/PCL10_AP4TimeAndPawns.cs: Timeshunt, Portal, Illusion, Phase, Perfect Skip, Organ- und Körper-Zeitumkehr, Ressurektion, Mind Control.
- 1.7/Source/PCL10_AP4WeaponsMeta.cs: Waffen, Geschoss-Echo, Skill Drain, Embedding, Multicast, Unmake und Metamagie.
- 1.7/Source/PCL10_AP4AdvancedCombat.cs: Gravity Pulse, Reverse Gravity, Meteore, Annihilate, Entomb und Causality.
- 1.7/Source/PCL10_AP4MetamagicPatches.cs: 2× Reichweite/Extend und ein Einmal-Schutz vor potentiell tödlichem Treffer.
- 1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml: alle 27 hochstufigen und spezialisierten Defs.
- 1.7/Defs/HediffDefs/PCL10_AP4Hediffs.xml und 1.7/Defs/ThingDefs/PCL10_AP4WorldObjects.xml: Health, Ausrüstung, portalfähige Weltobjekte, Meteore und Fallen.
- Languages/German/DefInjected/AbilityDef/PCL10_AP4Abilities.xml: alle deutschen Ability-Namen und Kurztexte.
- scripts/check_ap4.py: testet genau **87** eindeutige AbilityDefs und Levelverteilung **9/10/10/10/12/10/8/8/7/3** plus 27 Effektmodi, Werte, Verweise und deutsche Texte.

## Test- und Freigabegrenzen

1. **Nur kompiliert und statisch geprüft** – der echte RimWorld-1.7-Def-Lader, die tatsächlichen Skills, Harmony-Patches, Combat Extended und dynamische Wegsuche sind nicht getestet.
2. **Nicht alle 87 Psycasts haben bereits ihre endgültig vereinbarte Funktion.** Unvollständig gegenüber Originalwunsch sind insbesondere: lang anhaltendes Phase statt Einzel-Skip, 1:1-Illusion, Perfect-Skip-Ghostrotation per Q/E, Organ-Skip-Transfer, sichtbarer Flyer für Reverse Gravity, Portal zu nicht geladenen Weltkarten, absolut sicherer Causality-Todesschutz, vollständiger Drittmod-Barrier-Schutz.
3. **Grafiken/VFX** sind weitgehend Vanilla-Platzhalter; AP6 muss 87 eigene Icons, Partikel, eindeutige Warnungen und passende Texte liefern.
4. **Archotech Splinter fehlt noch** (AP5). Dieses Arbeitspaket muss die Aktivitätsquelle, den Boss, Kontrolle, Belohnung und Persistenz umsetzen.
5. **AP7** muss RimWorld 1.7 mit Royalty, Biotech, Harmony auf dem Mac tatsächlich testen, Logs auswerten, Def-/Modkonflikte beheben und erst dann eine Workshop-fertige Version freigeben.
6. Freigegebene lokale Spiel- und Workshop-Ordner sind nur als **schreibgeschützte Referenzen** zu verwenden. Keine originalen DLLs/Grafiken von fremden Workshop-Mods verteilen.
7. Der Mod-Ordner bleibt dauerhaft **Psycaster-Lvl-10**, die PackageId **phillipfrei.psycasterlvl10**.

## Referenzen

- [Aktuelle Zauberplanung](Zauberplanung.md) und [Importierte Referenzwerte](Importierte-Anpassungen.md).
- Originalreferenzen: Nutzerarchiv Psycast-Referenzmods(1).zip (Cooler Psycasts, More Psycasts), CoolerPsycastsTweaks.zip, Archiv.zip (Core-, Royalty- und Biotech-XML aus 1.6); letzteres nur **1.6-Referenz**, kein 1.7-Laufzeitbeweis.
- Neue Modquellen liegen vollständig im GitHub-Repository, unabhängig von Cooler Psycasts / Sleepy's als Pflichtmod.
