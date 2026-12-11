# AP8.6 – Balance: Psylink-Level 6

**Stand:** 11.12.2026. **Kosten, Neuralhitze und Abklingzeiten in GitHub-AbilityDefs umgesetzt; Ingame-Test noch ausstehend.**

Die **elf** auf Level 6 aktiven Psycasts entsprechen dem Kostenrahmen **20–45 % Psyfokus** und **35–50 Neuralhitze**. Jeder besitzt mindestens **2.500 Ticks = 1 Spielstunde** Abklingzeit. Für weitreichende Wirkungen werden eher die Abklingzeiten angehoben, als die Psyfokuswerte an die Obergrenze zu treiben.

| Fähigkeit (bestehender deutscher Anzeigename) | Psyfokus vorher → jetzt | Neuralhitze vorher → jetzt | Abklingzeit vorher → jetzt |
|---|---:|---:|---:|
| Geschwindigkeit III | 45 → **32 %** | 70 → **45** | 60.000 (1 Tag) → **180.000 (3 Tage)** |
| Tiefenregeneration | 40 → **32 %** | 55 → **45** | 60.000 (1 Tag) → **180.000 (3 Tage)** |
| Psychische Heilung | 80 → **40 %** | 100 → **50** | **180.000 (3 Tage)** unverändert |
| Tierbindung | 20 → **22 %** | 20 → **35** | **60.000 (1 Tag)** unverändert |
| Feuersturm | 56 → **38 %** | 70 → **50** | 10.000 (4 Std.) → **60.000 (1 Tag)** |
| Massenreflexion | 43 → **25 %** | 55 → **40** | 5.000 (2 Std.) → **15.000 (6 Std.)** |
| Zeitversatz | 30 → **28 %** | 38 → **40** | **120.000 (2 Tage)** unverändert |
| Reichweite erweitern | 19 → **20 %** | 20 → **35** | **15.000 (6 Std.)** unverändert |
| Perfekter Skip | 50 → **38 %** | 50 → **48** | **60.000 (1 Tag)** unverändert |
| Skipgewehr | 38 → **24 %** | 40 → **38** | 15.000 (6 Std.) → **60.000 (1 Tag)** |
| Fruchtbarkeits-Skip | 27 → **22 %** | 30 → **35** | 15.000 (6 Std.) → **30.000 (12 Std.)** |

**Bewusst unveränderte Mechaniken / offene Wirkungsabweichungen:**
- **Geschwindigkeit III:** Bestehender Code gewährt 2 Spieltage lang 4-fache Bewegung und bis zu 2,5-faches Angriffs-/Zieltempo. Die überarbeitete Nutzervorgabe (250 % Bewegung, 175 % Angriffstempo für 1 Tag) ist noch **nicht** umgesetzt.
- **Psychische Heilung:** Der Code behandelt sofort *einen* schwersten heilbaren Zustand, auch fehlende natürliche Körperteile; die umfassendere im Nutzerdokument angedachte Wirkung muss separat abgeglichen werden. Die expliziten Kosten in englischer und deutscher Beschreibung wurden jetzt auf **40 % / 50** korrigiert.
- **Feuersturm:** Noch **55 Burn-Grundschaden** und separate Bodenbrände im Radius 8. Die ausdrücklich gewünschten **100 Burn-Schaden** mit sinnvoller Hitzerüstungswirkung sind ein eigenes Wirkungsarbeitspaket. Kosten heute: 38 % / 50 / 1 Tag.
- **Massenreflexion:** Aktueller Code reflektiert nur **bereits fliegende** feindliche Projektile im Radius 9 unmittelbar. Die länger anhaltende 6-Stunden-Version aus dem neuen Plan ist noch nicht umgesetzt. Die neue *Abklingzeit* beträgt 6 Stunden, nicht die Schutzdauer.
- **Zeitversatz** wurde bereits auf Level 6 umgestuft und entfernt einen feindlichen Pawn bis zu 6 Stunden aus dem Schlachtfeld.
- **Reichweite erweitern** und **Tierbindung** wurden bereits in der Katalogbereinigung nach Level 6 versetzt.
- **Perfekter Skip:** Deutscher Beschreibungstext mit altem `50 % Psyfokus` wurde auf **38 %** korrigiert.
- **Fruchtbarkeits-Skip:** Die aktuelle Wirkung trifft einen Pawn und erhöht dessen Fertility-Wert. Das neue Nutzerziel ist eine **5×5-Fläche Pflanzenwachstum ×10 für 12 Stunden**; die Funktionsänderung bleibt offen.
- Neuralhitze-Kapazität, Buff-Dauern, Reichweiten, Schadensarten und C#-Mechaniken sind in AP8.6 **nicht geändert**.

**Regressionsprüfung:** `scripts/check_balance.py` sichert Level **1–6** mit exakten Sollwerten und meldet Auffälligkeiten auf Level 7–10 zunächst als Warnungen. Die Verteilung bleibt 9/9/10/8/9/11/9/8/6/3 = 82 Psycasts.

**Als Nächstes:** Level 7 kostenseitig prüfen. Die endgültige deutsche Endbenennung und grafische Neugestaltung sind separate Arbeitspakete; ein erfolgreicher GitHub-CI-Build ersetzt keinen tatsächlichen RimWorld-1.7-Ingame-Test.
