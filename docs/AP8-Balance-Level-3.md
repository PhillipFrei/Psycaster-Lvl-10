# AP8.3 – Balance: Psylink-Level 3

**Stand:** 11.12.2026. **In GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die zehn Level-3-Fähigkeiten entsprechen nun den Richtwerten: **10–18 % Psyfokus**, **15–25 Neuralhitze**. Jeder Psycast hat mindestens **2.500 Ticks (= 1 Spielstunde)** Abklingzeit. Für lang anhaltende Schutz- und Arbeitsfähigkeiten wird die Abklingzeit verlängert, statt die Psyfokuskosten hoch anzusetzen.

| Fähigkeit (deutscher Anzeigename) | Psyfokus vorher → jetzt | Hitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Geschwindigkeit II | 14 → **12 %** | 15 → **18** | keine → **10.000 Ticks (4 Std.)** |
| Entropische Reparatur | 20 → **12 %** | 20 → **18** | 2.500 → **10.000 Ticks (4 Std.)** |
| Feuerschild | 18 → **14 %** | 22 → **22** | keine → **60.000 Ticks (24 Std.)** |
| Kinetischer Schild I | 22 → **16 %** | 24 → **24** | keine → **30.000 Ticks (12 Std.)** |
| Erfrierungsstoß | 16 → **12 %** | 20 → **19** | 600 → **5.000 Ticks (2 Std.)** |
| Thermischer Schock | 17 → **13 %** | 22 → **20** | 600 → **5.000 Ticks (2 Std.)** |
| Massenbelastung | 20 → **15 %** | 25 → **23** | 3.000 → **15.000 Ticks (6 Std.)** |
| Betäubungsimpuls | 19 → **16 %** | 28 → **25** | 2.000 → **10.000 Ticks (4 Std.)** |
| Temperaturschild | 13 → **11 %** | 18 → **16** | keine → **30.000 Ticks (12 Std.)** |
| Arbeitseifer I | 9 → **11 %** | 14 → **17** | keine → **60.000 Ticks (24 Std.)** |

**Bewusst unverändert:** Auswirkungen, Effektdauer, Zielreichweiten, Flächenradien und Levelzuordnungen. Beispielsweise schützt Feuerschild bisher vor sämtlichem Burn-Schaden für 24 Stunden, Kinetischer Schild I absorbiert bis zu 80 Trefferpunkte in zwölf Stunden, und Betäubungsimpuls trifft Feinde im Radius vier Zellen. Diese Stärkeprofile werden bei der späteren Wirkungsbalance noch einmal mit höheren Leveln verglichen.

**Offene Punkte der Wirkungsprüfung:** Bei `EntropicMend` spricht die ursprüngliche DOCX von 25 % Reparatur, der aktuelle Code aber von bis zu 150 Trefferpunkten; bei `Frostbite` wird bei fehlender Frostbite-Schadensart auf Schnittschaden ausgewichen. Diese Unterschiede wurden nicht stillschweigend geändert.

**Regressionsprüfung:** `scripts/check_balance.py` sichert Level **1, 2 und 3** mit exakten Sollwerten und Warnungen für Level 4–10 ab. Der CI-Build prüft außerdem den vollständigen 82er-Katalog.

**Als Nächstes:** Level 4 kostenseitig prüfen. Die endgültige deutsche Endbenennung und grafische Neugestaltung stehen noch aus. Erfolgreicher GitHub-CI-Build ersetzt keinen tatsächlichen RimWorld-1.7-Ingame-Test.
