# AP8.1 – Balance: Psylink-Level 1

**Stand:** 11.12.2026. **In GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die Kosten entsprechen den beschlossenen Level-1-Bereichen: **5–10 % Psyfokus**, **10–20 Neuralhitze**. Jeder der neun Psycasts hat nun eine ausdrückliche **Abklingzeit von mindestens 2500 Ticks** (= eine Spielstunde). Einzelne Kosten wurden absichtlich am unteren Ende angesetzt.

| Fähigkeit (deutscher Anzeigename, ggf. in Lokalisierung noch vorläufig) | Psyfokus vorher → jetzt | Hitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Kältekugel | 10 → **7 %** | 8 → **10** | 6000 → **6000 Ticks** |
| Wärmekugel | 10 → **7 %** | 8 → **10** | 6000 → **6000 Ticks** |
| Blutstillung (bisher Hämostase) | 7 → **7 %** | 7 → **10** | keine → **5000 Ticks** |
| Heilungsverstärkung I (bisher Heilungsboost I) | 7 → **7 %** | 8 → **12** | keine → **5000 Ticks** |
| Steinwandlung (bisher Steinblöcke) | 8 → **6 %** | 8 → **10** | keine → **5000 Ticks** |
| Schicksalsweben (bisher Fate Weaving) | 8 → **8 %** | 16 → **16** | keine → **7500 Ticks** |
| Entzünden | 4 → **5 %** | 7 → **10** | 250 → **2500 Ticks** |
| Verzweiflung | 8 → **7 %** | 12 → **12** | keine → **5000 Ticks** |
| Geschwindigkeit I | 4 → **5 %** | 8 → **10** | keine → **5000 Ticks** |

**Bewusste Mechanik-Unverändertheit:** Die tatsächlichen Effekte, Reichweiten, Buff-Dauern und Level 1-Zuordnung bleiben in dieser Etappe unverändert. Schicksalsweben schützt vor genau einem feindlichen Treffer und hält höchstens zwölf Spielstunden. Die deutschsprachige Endbenennung ist weiterhin ein separates Arbeitspaket.

**Regressionsprüfung:** `scripts/check_balance.py` liest die 82 AbilityDefs, prüft die volle Levelverteilung, die neuen Level-1-Preise und die expliziten Cooldowns. Abweichungen für Levels 2–10 werden **nur als Warnungen protokolliert**, bis die jeweiligen Level freigegeben sind.

**Als Nächstes:** Level 2 kostenseitig prüfen; die Spezialmechaniken (Heilung, Execute, Firestorm, Transzendente Kausalität) separat finalisieren. Die generelle Neuralhitze-Maximalkapazität bleibt unverändert. Eine erfolgreiche CI-Kompilierung ist kein RimWorld-1.7-Ingame-Test.
