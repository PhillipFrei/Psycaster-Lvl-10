# AP8.5 – Balance: Psylink-Level 5

**Stand:** 11.12.2026. **In GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die neun auf Level 5 verbliebenen Fähigkeiten entsprechen nun den Richtwerten: **15–30 % Psyfokus**, **25–40 Neuralhitze**. Jeder Psycast hat mindestens **2.500 Ticks (= 1 Spielstunde)** Abklingzeit. Für besonders mächtige oder lang anhaltende Fähigkeiten wird die Abklingzeit verlängert, statt sehr hohe Psyfokuskosten anzusetzen.

| Fähigkeit (bestehender deutscher Anzeigename) | Psyfokus vorher → jetzt | Hitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Wohlbefinden (Wohnkomfort) | 25 → **16 %** | 24 → **25** | 60.000 → **30.000 Ticks (12 Std.)** |
| Entfesseltes Potenzial | 28 → **20 %** | 35 → **35** | 30.000 → **60.000 Ticks (24 Std.)** |
| Hinrichtung (Execute) | 40 → **30 %** | 50 → **40** | 10.000 → **900.000 Ticks (15 Tage)** |
| Psychische Rückkopplung | 27 → **19 %** | 36 → **34** | 4.000 → **10.000 Ticks (4 Std.)** |
| Jitterskip | 24 → **18 %** | 25 → **30** | 15.000 → **30.000 Ticks (12 Std.)** |
| Illusion | 28 → **20 %** | 30 → **32** | 15.000 → **30.000 Ticks (12 Std.)** |
| Phasensprung | 18 → **16 %** | 20 → **25** | 1.500 → **5.000 Ticks (2 Std.)** |
| Skipklinge | 27 → **20 %** | 30 → **30** | 15.000 → **60.000 Ticks (24 Std.)** |
| Arbeitseifer II | 16 → **16 %** | 28 → **30** | keine → **60.000 Ticks (24 Std.)** |

**Bewusst unverändert:**
- Level 5 hat nach der Katalogbereinigung neun aktive Fähigkeiten. **Echo** und **EmbedPsycast** wurden entfernt, **Extend** auf Level 6 verschoben.
- **Hinrichtung (Execute)** bleibt Level 5 und besitzt jetzt den sehr langen Cooldown von **15 Spieltagen**. **Kritisch: Der C#-Code führt noch keine garantierte Soforttötung aus, sondern 75 Quetschschaden mit Rüstungswirkung.** Die vom Benutzer gewünschte echte Hinrichtung wird als separates **Wirkungsarbeitspaket** nachgezogen. Dieser Etappe verändert nur Kosten, Hitze und Cooldown.
- **Entfesseltes Potenzial** bleibt technisch derzeit +40 % Nahkampfschaden und +25 % Angriffstempo; die deutlich stärkere überarbeitete Wirkung laut Nutzerdokument ist noch offen.
- **Phasensprung** bleibt zunächst ein einzelner Teleport durch Hindernisse; die längere Wanddurchquerung aus dem Nutzerdokument ist noch nicht implementiert.
- **Jitterskip** konsumiert während des Effekts weiterhin zusätzliche 1,5 % Psyfokus pro Ausweichvorgang. Diese laufenden Kosten sind unabhängig von den **18 % Aktivierungskosten**.
- Die Beschreibungen, aktiven Effekte, Levelzuordnung, Reichweiten und Wirkungsdauern sind nicht geändert worden.

**Regressionsprüfung:** `scripts/check_balance.py` sichert Level **1–5** mit exakten Sollwerten und meldet Auffälligkeiten auf Level 6–10 zunächst als Warnungen. Der GitHub-CI-Build prüft weiterhin den vollständigen 82er-Katalog.

**Als Nächstes:** Level 6 kostenseitig prüfen. Die endgültige deutsche Endbenennung und grafische Neugestaltung sind separate Arbeitspakete. GitHub-Builds ersetzen keinen RimWorld-1.7-Ingame-Test.
