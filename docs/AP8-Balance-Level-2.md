# AP8.2 – Balance: Psylink-Level 2

**Stand:** 11.12.2026. **In GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die neun auf Level 2 verbliebenen Fähigkeiten entsprechen nun den Richtwerten: **7–14 % Psyfokus**, **10–20 Neuralhitze**. Jeder Psycast hat mindestens **2.500 Ticks (= 1 Spielstunde)** Abklingzeit. Für stärkere bzw. großflächige Effekte wird der Cooldown gezielt verlängert, statt die Psyfokuskosten übermäßig zu erhöhen.

| Fähigkeit (aktueller deutscher Anzeigename) | Psyfokus vorher → jetzt | Hitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Psychische Ruhe | 10 → **8 %** | 10 → **12** | keine → **5.000 Ticks (2 Std.)** |
| Regen beschwören | 18 → **12 %** | 15 → **18** | 60.000 → **60.000 Ticks (24 Std.)** |
| Feuer löschen | 6 → **7 %** | 7 → **10** | 600 → **2.500 Ticks (1 Std.)** |
| Flammenschuss | 11 → **9 %** | 18 → **15** | 450 → **2.500 Ticks (1 Std.)** |
| Chemfuel-Skip | 14 → **9 %** | 18 → **15** | 1.200 → **5.000 Ticks (2 Std.)** |
| Raumverzerrung | 16 → **12 %** | 24 → **18** | 5.000 → **10.000 Ticks (4 Std.)** |
| Fallen beschwören | 16 → **12 %** | 22 → **20** | 3.000 → **15.000 Ticks (6 Std.)** |
| Betäubung | 7 → **7 %** | 12 → **10** | 650 → **2.500 Ticks (1 Std.)** |
| Guidance (Anzeigename noch nicht final deutsch) | 8 → **8 %** | 12 → **12** | keine → **60.000 Ticks (24 Std.)** |

**Bewusste Mechanik-Unverändertheit:**
- **Guidance** bleibt als Level-2-Fähigkeit mit seiner bisherigen Lernrate erhalten. Die zwölf Spielstunden etc. anderer Effekte bleiben ebenfalls unverändert.
- **Fallen beschwören (Trapraise)** bleibt Level 2 mit drei Fallen à 24 Stichschaden und zwei Tagen Fallenlebenszeit. Die längere Abklingzeit begrenzt das Stapeln von Fallen.
- **Feuer löschen** bleibt eine Radius-8-Flächenfähigkeit, **Flammenschuss** trifft ein Ziel und erzeugt Feuer; die Abklingzeiten sind nun ausdrücklich mindestens eine Spielstunde.
- **Tierbindung (BeastBond)** steht gemäß Katalogbeschluss inzwischen auf Level 6 und ist deshalb **nicht** Teil von AP8.2.

**Regressionsprüfung:** `scripts/check_balance.py` sichert jetzt Level **1 und 2** mit genauen Sollwerten und Warnungen für Level 3–10 ab. Der CI-Build prüft die vollständige 82er-Levelverteilung sowie alle vereinbarten Streichungen und Verschiebungen.

**Als Nächstes:** Level 3 kostenmäßig prüfen; die tatsächliche Wirksamkeit von Schadens-, Heilungs- und Schutzfähigkeiten später separat mit dem Dokument abgleichen. Eine erfolgreiche CI-Kompilierung ersetzt keinen tatsächlichen RimWorld-1.7-Ingame-Test.
