# AP8.8 – Temperatur und Phasing

85 Fähigkeiten. L4 Frostkugel −20 °C, Glutkugel +100 °C; je 14 % Psyfokus, 50 Neuralhitze (genehmigte Ausnahme), Reichweite 20, 0,5 s Warmup, 6000 Ticks CD, 180000 Ticks Lebensdauer. Vorhandener geschlossener Wärmeaustausch bleibt begrenzt; Zieltemperatur ist kein garantierter Istwert. Beide sind offensive Psycasts (hostile, Gewaltfähigkeit erforderlich). Zeitversatz L9 und Perfekter Skip L10 behalten alle anderen bisherigen Werte. Phasensprung L5 unverändert.

Phasing L10, Selbst, 75 % / 90 Hitze / 60000 Ticks CD, 1000 Sekunden Ability_Duration und 60000 Ticks HediffComp_Disappears, ohne PsychicSensitivity-Dauermultiplikator. 1 s Warmup als technischer Standard der Referenz. VEF Pflichtabhängigkeit (OskarPotocki.VanillaFactionsExpanded.Core), XML nutzt VEF.Hediffs.HediffComp_Phasing; keine kopierten Framework-Patches/DLLs. Neue Icons sind provisorische, eigene Piktogramme, noch ohne visuelle Freigabe.

VEF-Referenz: Source/VEF/Hediffs/Harmony/PhasingPatches.cs und Comps/HediffComp_Phasing.cs (1.7-Archiv 2023507013); Cooler Psycasts Phase.xml als XML-Vorbild. VEF nutzt einen Pawn-HashSet: parallele Phasing-Hediffs können sich beim Auslaufen beeinflussen; zusammen mit Cooler Psycasts testen. Speichern/Laden, Ablauf in Wand, Wegfindung, Dauer, Raumtemperatur und UI in RimWorld 1.7 testen. L8–10 Balance sonst weiterhin offen.
