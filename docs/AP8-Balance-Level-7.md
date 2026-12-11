# AP8.7 – Balance: Psylink-Level 7

**Stand:** 11.12.2026. **In GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die **neun** auf Level 7 aktiven Psycasts entsprechen dem Kostenrahmen **25–50 % Psyfokus** und **40–65 Neuralhitze**. Jeder besitzt mindestens **2.500 Ticks = 1 Spielstunde** Abklingzeit. Für lang anhaltende, großflächige oder sehr starke Wirkungen bleibt die Abklingzeit bewusst länger, während Psyfokus möglichst niedrig ist.

| Fähigkeit (bestehender deutscher Anzeigename) | Psyfokus vorher → jetzt | Neuralhitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Transzendente Heilungsblüte | 70 → **40 %** | 80 → **62** | 120.000 (2 Tage) → **180.000 (3 Tage)** |
| Lernen | 35 → **29 %** | 30 → **42** | **60.000 (1 Tag)** unverändert |
| Verzweiflungswelle | 45 → **27 %** | 60 → **42** | 9.000 (3,6 Std.) → **15.000 (6 Std.)** |
| Meteor | 54 → **40 %** | 65 → **60** | 40.000 (16 Std.) → **60.000 (1 Tag)** |
| Portal | 55 → **34 %** | 55 → **50** | 60.000 (1 Tag) → **120.000 (2 Tage)** |
| Verletzungstransfer | 37 → **28 %** | 45 → **42** | 15.000 (6 Std.) → **30.000 (12 Std.)** |
| Kampffertigkeit entziehen | 22 → **25 %** | 28 → **40** | **60.000 (1 Tag)** unverändert |
| Einschließen | 45 → **29 %** | 50 → **45** | 15.000 (6 Std.) → **30.000 (12 Std.)** |
| Auflösen (Unmake) | 55 → **30 %** | 80 → **45** | **420.000 (7 Tage)** unverändert |

**Bewusst unveränderte Mechaniken / offene Wirkungsprüfung:**
- **Transzendente Heilungsblüte:** Die Level-7-Fassung bleibt aktiv; die ehemalige Level-6-Version ist entfernt. Bestehende Wirkung: Gebiet Radius 10, fünffache Wundheilung, dreifacher Immunitätszuwachs, zusätzliche Heilung. Für sehr starken Gruppeneffekt drei Tage Cooldown.
- **Lernen:** Weiterhin 10.000 Basis-XP in einer wählbaren Fertigkeit × psychischer Sensitivität, ein Tag Cooldown.
- **Verzweiflungswelle:** Weiterhin −35 Stimmung im Radius 10 für sechs Stunden. Verbleibt laut Benutzerentscheidung auf Level 7.
- **Meteor:** Realer Meteoreinschlag / Flächenschaden bleibt unverändert. Anpassung nur der Kosten und des Cooldowns.
- **Portal:** Verbindet bereits geladene Karten, Wirkung laut Lokalisierung ein Spieltag; zweitägige *Abklingzeit* ist davon getrennt.
- **Verletzungstransfer:** Überträgt weiterhin genau eine behandelbare Verletzung auf einen Feind. Level und Wirkung noch nicht geändert.
- **Kampffertigkeit entziehen:** Reduziert eine gegnerische Kampffertigkeit um vier für zwei Stunden; die bestehende Wiederherstellung von **50 Psyfokus-Prozentpunkten** bleibt. Bei **25 % Aktivierungskosten** ist dieser Psycast bewusst eine Fokusquelle mit effektiver positiver Bilanz, soweit die übrigen Mechaniken dies erlauben. Abklingzeit ein Spieltag.
- **Einschließen:** Psychische Steinwände um ein Ziel für sechs Stunden; Cooldown zwölf Stunden.
- **Auflösen (Unmake):** Bereits von Level 10 nach Level 7 verschoben; stellt ursprüngliche Bau-/Rezeptzutaten so weit möglich wieder her. Sieben Tage Cooldown bleiben erhalten.
- Buff-Dauer, Flächengröße, Schadensarten, Mechaniken, Reichweiten, Übersetzungen sowie generelle Neuralhitze-Kapazität bleiben in AP8.7 unverändert.

**Regressionsprüfung:** `scripts/check_balance.py` sichert Levels **1–7** mit exakten Sollwerten und meldet Auffälligkeiten auf Levels 8–10 zunächst als Warnungen. Die Verteilung bleibt 9/9/10/8/9/11/9/8/6/3 = 82 Psycasts.

**Als Nächstes:** Level 8 kostenseitig prüfen. Die endgültige deutsche Endbenennung und grafische Neugestaltung sind separate Arbeitspakete; ein erfolgreicher GitHub-CI-Build ersetzt keinen tatsächlichen RimWorld-1.7-Ingame-Test.
