# Arbeitsregeln fuer Projekt-Agents

Diese Datei gilt fuer das gesamte Repository. Aktuelle Nutzerauftraege bestimmen
Ziel und Umfang; spezifischere `AGENTS.md`-Dateien gelten fuer ihren Unterordner.

## Einstieg und Projektwissen

1. Zuerst `docs/project-state.md` vollstaendig lesen.
2. `Subagents.md` fuer Rollen, Dateizustaendigkeiten und Uebergaben lesen.
3. Danach nur die aufgabenrelevanten Fach- und Technikdokumente lesen.
4. Vor Aenderungen den Arbeitsbaum und den tatsaechlichen Codezustand pruefen.

Historische Abschnitte in README, Backlog und Projektstand beschreiben teilweise
noch Stickfigures und Rigs. Aktuell sind echte 2D-Charaktersprites die Kampffiguren;
Rain und Lasswell bilden den ersten Referenzkampf. Keine sichtbaren Stickfigure-
oder Rig-Fallbacks neu einfuehren. Vorhandenen Legacy-Code nicht ohne konkreten
Auftrag pauschal entfernen. Bei Widerspruechen neuere bestaetigte Entscheidungen
beruecksichtigen und verbleibende Unsicherheit benennen.

## Architektur und Wartbarkeit

- Abhaengigkeiten zeigen nach innen: Unity -> Application -> Domain;
  Content -> Domain; KI-Infrastruktur -> Generation / Content.
- `Game.Domain` bleibt frei von Unity, Netzwerk, Dateizugriff und KI-Anbietern.
- Die Domain berechnet die vollstaendige Runde deterministisch. Animation,
  Kamera, Audio und VFX stellen aufgeloeste Ergebnisse dar; sie berechnen keinen
  Schaden und aendern keinen Matchzustand.
- UI meldet Absichten an Application-Services. Keine neuen direkten Mutationen
  des Matchzustands aus Views oder UI-Callbacks einfuehren.
- Charakter, Waffenklasse, Build, Regelkarte und Animationsrezept bleiben getrennt.
- Inhalte verwenden stabile IDs und validierte, versionierte Kataloge.
  Speicherstaende und Replays bei Vertragsaenderungen kompatibel halten oder
  ausdruecklich migrieren.
- Neue Effekte durch typisierte, wiederverwendbare Bausteine ergaenzen.
  Keine Figur-Sonderfaelle im zentralen Resolver und keine globalen GameManager.
- Generative KI liefert nur kontrollierte Kampagneninhalte und Waffenbilder.
  Kampfwerte und Mechaniken kommen aus validierten Regeln und Katalogen.
  Das Spiel muss ohne die optionalen lokalen KI-Dienste funktionieren.
- Keine unaufgeforderten Balanceaenderungen oder Aenderungen bestaetigter Regeln.
  Vier unabhaengige Positionszeiger verfolgen die jeweils fuenf Felder der
  beiden Angriffs- und beiden Verteidigungsreihen.

## Zusammenarbeit und sichere Aenderungen

- Aufgaben klein und pruefbar zuschneiden. Rollen bedeuten keine pauschale
  Erlaubnis, den gesamten eigenen Bereich umzubauen.
- Vor Delegation Ziel, erlaubte Dateien, gemeinsame Vertraege und Abnahme nennen.
  Schreibbereiche aktiver Agents duerfen sich nicht ueberschneiden.
- Bestehende lokale Aenderungen erhalten; fremde Arbeit nicht zuruecksetzen.
  Keine Commits, Resets, Bereinigungen oder grossen Verschiebungen ohne Auftrag.
- Lokale Textaenderungen mit `apply_patch` vornehmen. Generierte Assets durch die
  vorhandene Pipeline erzeugen; Unity-Metadaten erhalten.
- Unity-Projekteinstellungen, gemeinsame Testdateien und Asset-Exporte brauchen
  einen einzelnen verantwortlichen Schreiber. Nicht mehrere Unity-Instanzen
  gleichzeitig dasselbe Projekt bearbeiten lassen.

## Verifikation und Abschluss

- Auf der niedrigsten sinnvollen Schicht pruefen. Regelkorrekturen erhalten
  einen passenden Regressionstest; reine Dokumentationsaenderungen brauchen
  keine Laufzeittests.
- Der Gesamtcheck fuer .NET und beide Python-Worker ist
  `powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1`.
  Er verwendet `--no-restore` und benoetigt vorbereitete Abhaengigkeiten.
  Unity-EditMode-/PlayMode-Tests werden separat ausgefuehrt.
- Visuelle Aenderungen im aktiven Spritepfad pruefen. Beide Seiten, Blickrichtung,
  Bodenlinie, Groesse und Trefferkontakte beruecksichtigen. Bestandene Logiktests
  ersetzen keine visuelle Abnahme.
- Nur tatsaechlich ausgefuehrte Checks als bestanden melden. Offene oder blockierte
  Pruefungen und verbleibende Risiken deutlich nennen.
- Projektpraegende Aenderungen in `docs/project-state.md` und dem betroffenen
  Detaildokument sowie Entscheidungsprotokoll oder Backlog festhalten.
  Zentrale Dokumente werden vom koordinierenden Hauptagent zusammengefuehrt.

