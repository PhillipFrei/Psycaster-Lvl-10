# Psycaster – Durchgang 1

Basis AP 14.28, Branch ap14-spell-review. Buildstatus jeweils in GitHub Actions prüfen. Spieltest offen.

## AP 14.28.1
Mehrfachzauber prüft vor der Auswahl und unmittelbar vor Aktivierung die Effekte des gewählten Zaubers. Radius 6, alle Fraktionen außer dem Zauberer. Test mit ausschließlich Mechs für Gammastrahl, nackten Zielen für Entkleiden und einem Ziel, das während der Vorbereitung den Kreis verlässt.

Build 50301209704 erfolgreich.

## AP 14.28.2
Gammastrahl verknüpft neue oder zusammengeführte Verbrennungen. Gebäude pro Impuls oder Einschlag zusammengefasst. Überlebte Hinrichtungen explizit vermerkt. Flammenschuss behält das native Projektilprotokoll und ergänzt bei direktem Tod die Ursache. Spieltest mit vorhandener unbehandelter Verbrennung, mehreren Mauern und wiederbelebtem Pawn offen.

Build 50301393521 erfolgreich.

## AP 14.28.3
ApparelArmor einschließlich Unterkategorien. Treffer speichert Rüstungs-IDs beim Pawn. Ersatzteile bleiben verschont. Ohne Rüstung wird Eigenschutz halbiert. Vorhandene Effekte aus älteren Spielständen übernehmen beim Laden einmalig die aktuelle Ausrüstung ohne erneuten Verschleiß. Test mit Schutzweste unter Mantel, Helm, Jackenwechsel, Speichern und Laden, mit und ohne Armor Integrity offen.

Nächster Durchgang: AP 14.29 und AP 14.28.4. Für den vollständigen Mod werden weiterhin die separat bereitgestellten Weltgrafiken benötigt.

## AP 14.29
AP 14.28.3 Build 50301586673 erfolgreich. Steinblöcke 20 bis 100 % Sensitivität, danach linear auf 100 bei 500 %. Ganze Stapel mit Rücknahme bei Platzmangel. Meteor feindlich, Bodenziel und bisherige Kosten unverändert.
Spieltest mit 100 %, 250 %, 400 %, 500 % und 700 % sowie blockierter Umgebung und gestapelten Brocken offen.

AP 14.29 Build 50304017098 erfolgreich.

## AP 14.28.4 – Bestandsprüfung
scripts/package_ap14284.py prüft das innere Build-ZIP und ergänzt ausschließlich verifizierte Grafiken aus einem installierten ZIP. 85 Gizmos im Build, 26 Weltgrafiken (einschließlich der früheren SkipScreen.png), 2 Waffen und 3 Siegel extern. Negativtest ohne Zusatzgrafiken meldet 31 fehlende Dateien. Für die Vollsicherung fehlt der bereitgestellte Modordner. Die Weltgrafiken lassen sich aus Hashwerten allein nicht rekonstruieren.

## AP 14.30 – Installationsprüfung
ZIP AP 14.23.2 geprüft. 113 korrekte Originalgrafiken (85 Fähigkeiten, 26 Weltgrafiken, 2 Waffen). Kein alter Programmcode übernommen. Für die Siegel kann das separate AP-14.25-Update als viertes Argument an scripts/package_ap14284.py übergeben werden. Nur bei expliziter Option --legacy-seals kommen stattdessen EnergyRing, ShieldField und SkipScreen zum Einsatz. Standardprüfung verlangt die 116 Originalprüfsummen. Getrennte Prüfung des Installationspakets einschließlich PNG-CRC, XML, Grafikpfaden und Assemblies. Spieltest auf dem Mac bleibt offen.

## AP 14.31
Psycast-Auswahl über Kopf-Gizmo mit Stufe und Dialog mit Suche, Herkunft und vollständiger Beschreibung. Verwendet das vorhandene Motiv PsychicCalm. Menü schließen lässt das Auswahlrecht bestehen. Basispaket AP 14.30.1 mit kinetischer Kapazität 200/800 beibehalten. Im Spiel prüfen: Abbrechen, Speichern/Laden, erneutes Öffnen, nur einmal erlernen, Stufe 10 und fremde Icons.
