# AP8.4 – Balance: Psylink-Level 4

**Stand:** 11.12.2026. **In GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die acht auf Level 4 verbliebenen Fähigkeiten entsprechen nun den Richtwerten: **12–24 % Psyfokus**, **20–30 Neuralhitze**. Jeder Psycast hat mindestens **2.500 Ticks (= 1 Spielstunde)** Abklingzeit. Für starke Flächen- und Schutzwirkungen verlängern wir die Abklingzeit anstelle sehr hoher Psyfokuskosten.

| Fähigkeit (bestehender deutscher Anzeigename) | Psyfokus vorher → jetzt | Hitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Heilungsboost II | 23 → **16 %** | 25 → **23** | keine → **60.000 Ticks (24 Std.)** |
| Erwecken | 20 → **14 %** | 20 → **20** | 60.000 → **60.000 Ticks (24 Std.)** |
| Vanometrische Ladung | 18 → **13 %** | 20 → **20** | 2.500 → **15.000 Ticks (6 Std.)** |
| Weltraumschrott-Einschlag (Dart) | 29 → **18 %** | 45 → **28** | 6.000 → **15.000 Ticks (6 Std.)** |
| Rüstungsbruch | 24 → **16 %** | 28 → **24** | 4.000 → **15.000 Ticks (6 Std.)** |
| Skipscreen | 33 → **21 %** | 42 → **30** | 10.000 → **60.000 Ticks (24 Std.)** |
| Massenbetäubung | 30 → **20 %** | 45 → **30** | 5.500 → **30.000 Ticks (12 Std.)** |
| Entkleiden (Strip) | 22 → **15 %** | 30 → **24** | 3.000 → **15.000 Ticks (6 Std.)** |

**Bewusst unverändert:**
- Level 4 umfasst **8** statt ursprünglich 10 Fähigkeiten. Gruppen-Schicksalsweben ist gestrichen; Timeshunt (Zeitversatz) ist nach Level 6 verschoben.
- **Skipscreen** bleibt Level 4. Der stationäre Radius-6-Projektilschutz hält weiterhin zwölf Stunden und besitzt jetzt 24 Spielstunden Abklingzeit.
- **Massenbetäubung** bleibt bei Radius 8 und 360 Ticks Betäubung; eine zwölfstündige Abklingzeit begrenzt die Anwendung.
- **Dart** bleibt bei 55 Explosionsschaden im Radius 3; die Schadens-/Kollisionslogik wird später beim Wirkungsabgleich beurteilt.
- **Vanometrische Ladung** bleibt bei 5.000 Wd bzw. Wiederherstellung geeigneter Mech-Energie. **Heilungsboost II** behält seine bestehenden Heil-/Immunitätsfaktoren.

**Regressionsprüfung:** `scripts/check_balance.py` sichert Level **1–4** mit exakten Sollwerten ab und meldet Auffälligkeiten auf Level 5–10 zunächst als Warnungen. Andere Level sind nicht stillschweigend neu bepreist worden.

**Als Nächstes:** Level 5 kostenseitig prüfen. Die endgültige deutsche Endbenennung und grafische Neugestaltung sind separate Arbeitspakete. GitHub-Builds ersetzen keinen RimWorld-1.7-Ingame-Test.
