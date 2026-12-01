# Stick Card Roguelike

Ein mobiles, charakterbasiertes Karten-Kampfspiel mit verdeckter Rundenplanung,
wechselnder Initiative und einer Roguelike-Kampagne. Beide Seiten planen ihre
Angriffe und Verteidigungen; anschließend wird die gesamte Runde berechnet und
als zusammenhängendes 2D-Sprite-Duell abgespielt.

Der Arbeitsname stammt aus der frühen Stickfigure-Phase. Die aktuelle visuelle
Richtung verwendet animierte Charaktersprites und einen erweiterbaren Kader mit
eigenen Decks und Fähigkeiten.

## Projektstatus

Das Projekt ist ein spielbarer Entwicklungsprototyp für Smartphone-Querformat.
Regelkern, Kampagnenablauf, Karten- und Waffenmechaniken sowie optionale lokale
KI-Dienste sind vorhanden. Charaktercontent, Kampfinszenierung und mobile
Darstellung werden weiter ausgebaut; Balance und finale Produktionsgrafik stehen
noch aus.

Der zentrale Charakterkatalog enthält **40 Figuren**, darunter Rain, Lasswell,
Fina, Sakura, Nichol, Charlotte, Lightning, Cloud, Terra, Tifa und weitere.
Die Katalogisierung bedeutet noch nicht, dass jede Figur bereits ein vollständiges
eigenes Deck und einen abgenommenen Animationssatz besitzt.

Rain und Lasswell bilden den ersten Referenzkampf für die Sprite-Integration.
Das Spiel ist auf weitere Charaktere ausgelegt: Charakteridentität, Karten,
Waffenklasse, Build und Animationsrezepte sind getrennte, erweiterbare Datenbereiche.

## Spielprinzip

1. Beide Seiten belegen verdeckt jeweils fünf Angriffs- und fünf Verteidigungsfelder.
   Verwendet werden Handkarten oder kostenlose Basisaktionen.
2. Nach Bestätigung beider Pläne berechnet der Regelkern die komplette Runde.
3. Der Angreifer vergleicht seine nächste Attacke mit der nächsten Verteidigung
   des Gegners. Ein Treffer behält die Initiative; ein Konter wechselt sie.
4. Eine gemeinsame Timeline spielt das Ergebnis als kontinuierlichen Kampf ab.
   Anschließend folgt die nächste Planung oder das Kampfende.

| Angriff | Wird gekontert durch |
| --- | --- |
| Leichter Angriff | Parieren |
| Schwerer Angriff | Blocken |
| Klassenangriff | Ausweichen |

Jeder Spieler besitzt einen Angriffs- und einen Verteidigungszeiger, insgesamt
also **vier unabhängige Zeiger für vier Reihen mit jeweils fünf Feldern**.
Nur die beiden im aktuellen Vergleich verwendeten Zeiger werden weitergesetzt.

Beispiel: Spieler 1 wird bei Angriff 3 durch Verteidigung 3 gekontert.
Hat Spieler 2 noch nicht angegriffen, beginnt er mit Angriff 1 gegen Verteidigung 1
von Spieler 1. Bei einem späteren Initiativewechsel setzt Spieler 1 mit Angriff 4 fort.

Ein Konter gegen Angriff 5 übergibt ebenfalls die Initiative. Die andere Seite
kann ihre verbleibende Kette ausspielen. Erhält eine Seite ohne verbleibenden
Angriff erneut die Initiative, endet die Runde. Ab Runde 2 wechselt der
Rundenstarter automatisch zwischen den Spielern.

### Karten und Builds

- 100 Startlebenspunkte; kostenlose Basisangriffe verursachen im Prototyp 1 Schaden,
  eine einfache Standard-Angriffskarte 2 Schaden.
- Fünf Startkarten, ab Runde 2 zwei zusätzliche Karten und ein Handlimit von acht.
- Bei leerem Deck wird der Friedhof deterministisch in einen neuen Nachziehstapel
  gemischt. Nur tatsächlich aufgedeckte Karten werden verbraucht.
- Nicht erreichte Karten bleiben vorläufig auf der Hand; die endgültige Regel ist offen.
- Ein Schild schützt vor genau einer Angriffsaktion einschließlich ihrer Treffer
  und Statuseffekte.
- Vorhandene Waffen-Builds: Kraft, Krit, Blutung, Gift und Lebensraub.
- Karten-Tags verbinden passende Karten mit Waffen-Synergien.

Rains erster charakterbezogener Pool umfasst 20 Karten mit jeweils genau drei
Animationsclips pro Rezept. Dreifachschnitt und Feuerklinge sind laut dokumentiertem
Abnahmestand visuell freigegeben; 18 weitere Rezepte benötigen noch ihre Einzelabnahme.
Weitere Charakterdecks und Animationsrezepte werden schrittweise ergänzt.

Die vollständigen Regeln und die Effektreihenfolge stehen im
[Spieldesign](docs/game-design.md).

## Vorhandene Funktionen

| Bereich | Stand des Prototyps |
| --- | --- |
| Kampf | Verdeckte Planabgabe, deterministische Auflösung, Konter, Karten- und Statuseffekte |
| Kampagne | Verzweigte Karte, Begegnungen, Karten-/Waffenbelohnungen, Boss und Run-Abschluss |
| Gegner | Drei deterministische Planungsprofile und lebenspunktgesteuerte Bossphasen |
| Speichern | Versionierte Match- und Kampagnenarchive, Autosaves und Fortsetzen |
| Darstellung | Vorausberechnete Duell-Timeline, Sprite-Wiedergabe, Kontaktbewegung, Kamera, Audio und VFX |
| Mobile UX | Querformat, Safe Area, Touch-Planung und HUD-arme Kampfansicht |
| Entwicklungswerkzeuge | Combat Animation Lab und durchsuchbarer Sprite-/Animationsbrowser |
| Generierung | Optionale lokale Kampagnen- und Waffen-Worker mit validierten Ergebnissen und Fallbacks |

Die Kampfdarstellung berechnet keine Regeln. Auch mehrere sichtbare Schwertschläge
innerhalb einer Animation erzeugen nicht automatisch zusätzliche Regelangriffe.

## Architektur und Technologien

Das Projekt ist ein modularer Monolith mit nach innen gerichteten Abhängigkeiten:

```text
Unity Client ───────────────> Game.Application ──> Game.Domain
Unity Content-Adapter ──────> Game.Content ──────> Game.Domain
Lokale KI-Adapter ──────────> Game.Generation ───> Game.Content
```

- **Unity / C#:** Oberfläche, Sprite-Duelle, Kamera, Audio und Effekte.
- **Game.Domain:** Unity-unabhängige Kampf- und Kampagnenregeln.
- **Game.Application:** Anwendungsfälle für Matches, Pläne, Kampagnen und Archive.
- **Game.Content:** Validierte Charakter-, Karten-, Deck- und Waffenkataloge.
- **Game.Generation:** Anbieterunabhängige Generierungsabläufe.
- **Python:** Lokale KI-Worker und Werkzeuge für Sprite- und Asset-Verarbeitung.
- **xUnit / Unity Test Framework / unittest:** Tests auf den jeweiligen Schichten.

Stabile IDs, versionierte Speicherformate und getrennte Animationsrezepte erlauben,
Content und Darstellung auszubauen, ohne Schadenslogik in den Sprite-Player zu verlagern.
Details stehen in der [technischen Architektur](docs/technical-architecture.md).

## Repository-Struktur

```text
client/UnityClient/          Unity-Projekt und mobile Darstellung
src/
  Game.Domain/              Kampf- und Kampagnendomäne
  Game.Application/         Anwendungsfälle und Ablaufkoordination
  Game.Content/             Validierte Content-Verträge und Kataloge
  Game.Generation/          Generierungsabläufe und Anbieter-Ports
  Game.Generation.LocalAi/  Lokale C#-Adapter
tests/                      .NET-Tests
services/
  campaign_ai_worker/        Kampagnengenerierung
  weapon_ai_worker/          Waffenbilder und Trainingswerkzeuge
scripts/                    Buildsynchronisierung, Tests und Asset-Werkzeuge
docs/                       Regeln, Architektur, Entscheidungen und Projektstand
art/                        Arbeitsmaterial für Grafik und Animation
examples/                   Beispielaufträge und Referenzdaten
AGENTS.md                   Gemeinsame Arbeitsregeln für Entwicklungsagents
Subagents.md                Rollen, Dateizuständigkeiten und Übergaben
```

## Lokal starten

Die folgenden Befehle werden in PowerShell im Repository-Stamm ausgeführt.

### Voraussetzungen

- Unity Hub und **Unity 6000.3.26f1**, entsprechend
  `client/UnityClient/ProjectSettings/ProjectVersion.txt`.
- **.NET SDK 7.0.317** gemäß `global.json`; die Einstellung `latestPatch`
  erlaubt neuere Patches desselben SDK-Featurebands.
  Die Unity-Regelbibliotheken zielen auf `netstandard2.1`, Tests und lokale
  C#-Adapter auf `net7.0`.
- Python für die Worker-Tests und Entwicklungswerkzeuge.
- Für echte lokale KI zusätzlich die unten beschriebenen Modelle und Abhängigkeiten.

Die normalen Kämpfe und die Standardkampagne benötigen keinen laufenden KI-Dienst.

### 1. .NET-Abhängigkeiten vorbereiten

Die Skripte für Tests und Unity-Synchronisierung verwenden `--no-restore`.
Daher auf einer neuen Entwicklungsumgebung zuerst:

```powershell
$env:DOTNET_CLI_HOME = Join-Path $PWD '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $PWD '.nuget-packages'
dotnet restore .\StickCardRoguelike.sln
```

### 2. Regelbibliotheken mit Unity synchronisieren

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\sync-unity-dependencies.ps1
```

Das Skript baut Domain, Application, Content und Generation und kopiert deren
Assemblies nach `client/UnityClient/Assets/Plugins/Managed`.
Nach Änderungen an diesen Bibliotheken erneut synchronisieren.

### 3. Spiel im Editor öffnen

1. In Unity Hub das Projekt `client/UnityClient` hinzufügen und mit der oben
   angegebenen Editorversion öffnen.
2. `Assets/Scenes/SampleScene.unity` öffnen und Play starten.
3. Einen neuen Run beginnen oder einen vorhandenen Kampagnenstand fortsetzen.
4. Im Kampf eine Karte oder Basisaktion wählen und das passende Feld antippen.
   Sobald alle zehn eigenen Felder belegt sind, den Plan bestätigen.

Nach Kämpfen führt der Run zurück zur Karte beziehungsweise zur Belohnungsauswahl.
`FORTSETZEN` lädt einen gültigen Autosave. Noch nicht bestätigte Planungsfelder
sind ein UI-Entwurf und werden nicht gespeichert.

Über `ANIMATION LAB` lassen sich Kampfszenarien getrennt vom laufenden Match
prüfen. `SPRITES` öffnet den Referenzbrowser mit Suche und Animationsvorschau.

## Optionale lokale KI

Generative KI hat zwei Aufgaben: Kampagneninhalte innerhalb erlaubter Vorlagen
gestalten und Waffenbilder erzeugen. Regeln, Schaden und Effekte bleiben durch
validierte Kataloge bestimmt. Vorhandene deterministische Gegnerstrategien sind
davon unabhängig.

### Kampagnen-Worker

Ohne Modell lässt sich der HTTP-Ablauf mit einer deterministischen Vorlage prüfen:

```powershell
python -m services.campaign_ai_worker --engine template
```

Für den Modellbetrieb zuerst Ollama und `qwen3:4b` bereitstellen:

```powershell
ollama pull qwen3:4b
python -m services.campaign_ai_worker --engine ollama --model qwen3:4b
```

Der Worker läuft lokal auf `127.0.0.1:8766`. Im Spiel erfolgt der Einstieg über
`KI-KAMPAGNE`. Ergebnisse werden validiert; nach höchstens einem Reparaturversuch
verwendet das Spiel bei Fehlern seine Standardkampagne.

### Waffen-Worker

Für den deterministischen Test-Renderer ist kein Bildmodell erforderlich:

```powershell
python -m services.weapon_ai_worker --port 8765
```

Der echte SDXL-Pfad benötigt die zusätzliche Python-/CUDA-Umgebung und lokal
heruntergeladene Modellgewichte. Das vorhandene Setup-Skript installiert die
Abhängigkeiten und prüft CUDA:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\setup-ai-worker.ps1 -DownloadModel
$env:HF_HOME = Join-Path $PWD '.model-cache\huggingface'
.\.venv\Scripts\python.exe -m services.weapon_ai_worker --engine sdxl --port 8765
```

Ein vorhandenes trainiertes Waffen-LoRA kann zusätzlich über
`--lora <lokaler-modellordner>` geladen werden. Modellcache und trainierte Gewichte
sind nicht als selbstverständlicher Bestandteil eines frischen Checkouts vorausgesetzt.

`KI-WAFFENSCHMIEDE` zeigt zunächst einen Entwurf. Erst `UEBERNEHMEN`
registriert die Variante dauerhaft. Ein generiertes Bild bestimmt keine Kampfwerte.

Weitere Hinweise zu Konfiguration und Training:

- [Kampagnen-Worker](services/campaign_ai_worker/README.md)
- [Waffen-Worker und LoRA-Werkzeuge](services/weapon_ai_worker/README.md)
- [Generierungsarchitektur](docs/generative-content.md)

## Tests und Qualität

Nach dem Restore den Gesamtcheck starten:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

Optional für Release:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1 -Configuration Release
```

Das Skript führt die .NET-Tests und die Python-Tests **beider** Worker aus.
Wenn vorhanden, verwendet es `.venv/Scripts/python.exe`, andernfalls `python`.
Modellbetrieb und visuelle Ergebnisse sind durch diese Tests nicht automatisch abgenommen.

Unity-EditMode- und PlayMode-Tests separat im Unity Test Runner ausführen.
Für Animationsänderungen zusätzlich beide Kampfseiten, Blickrichtung, Figurenmaßstab,
Bodenlinie, Trefferkontakte und Combo-Übergänge im aktiven Spritepfad prüfen.
Historische Testergebnisse stehen im [Projektstand](docs/project-state.md).

## Content- und Sprite-Pipeline

Charaktervarianten werden zu gemeinsamen Figurenfamilien mit nachvollziehbaren
Quell-IDs zusammengeführt. Kartenregeln und Animationsrezepte bleiben getrennt:
Die stabile Karten-ID verbindet ein berechnetes Kampfereignis mit seinem Rezept.

Der mobile Atlasexport übernimmt nur visuell freigegebene `PreviewApproved`-Rezepte.
`SourceSelected` bezeichnet ausgewählte Quellen, keine fertige visuelle Abnahme.
Weitere Karten benötigen ihre eigene Frame-, Kontakt- und Bewegungsprüfung.

Der Entwicklungsbrowser liest Referenzanimationen bei Auswahl aus einem externen
Quellarchiv. Dieses Archiv und die Python-Dekodierung sind keine vorgesehenen mobilen
Laufzeitabhängigkeiten. Lokale Einrichtung und Werkzeuge sind unter
[FFBE-Vorschau-Pipeline](scripts/ffbe_preview/README.md) dokumentiert.

## Nächste Schritte und Grenzen

- Rain/Lasswell als Referenzduell weiter abstimmen: Bodenlinie, Tempo und Kontaktbewegung.
- Die übrigen Rain-Rezepte einzeln abnehmen und Lasswells eigenes Deck ausarbeiten.
- Weitere Charaktere mit eigenen Decks und vollständigen Animationssätzen ergänzen;
  zum Mindestumfang gehören Idle, Bewegung, Angriff, Treffer, Verteidigung und Sieg.
- Zielgeräte, Leistungsbudget und spätere Spielbalance bestimmen.
- Offene Kartenregeln, darunter nicht erreichte Karten, endgültig entscheiden.
- Einen späteren Multiplayer-Backendansatz festlegen.

Legacy-Stickfigure- und Rig-Code liegt teilweise noch im Repository; die aktuelle
Art-Richtung verwendet Charaktersprites. Die Kataloggröße ist kein Maß für bereits
fertigen Produktionscontent.

## Assets und Nutzungsrechte

Die verwendeten Final-Fantasy-Brave-Exvius-Referenzassets dienen dem internen
Prototyping und der Animationsanalyse. Ihre Anwesenheit im Arbeitsordner stellt
keine Veröffentlichungslizenz dar. Vor einer Veröffentlichung müssen sie durch
eigene oder entsprechend lizenzierte Produktionsassets ersetzt werden.

## Weiterführende Dokumentation

| Dokument | Inhalt |
| --- | --- |
| [Projektstand](docs/project-state.md) | Zentraler Einstieg und dokumentierter Abnahmestand |
| [Spieldesign](docs/game-design.md) | Kampfregeln und Effektreihenfolge |
| [Technische Architektur](docs/technical-architecture.md) | Module, Abhängigkeiten, Speichern und Replay |
| [Content-Katalog](docs/content-catalog.md) | Karten, Decks und Begegnungen |
| [Rain-Kartenpool](docs/rain-card-pool-v0.1.md) | Erster charakterbezogener Pool mit 20 Karten |
| [Mobile Planung](docs/mobile-planning-wireframe.md) | Zehn Felder und Touch-Bedienung |
| [Mobile Kampfauflösung](docs/mobile-resolution-wireframe.md) | HUD-arme Duellansicht |
| [Animationstiming](docs/combat-animation-timing.md) | Kontakt- und Zeitverträge |
| [Backlog](docs/preproduction-backlog.md) | Offene und abgeschlossene Aufgaben |
| [Entscheidungsprotokoll](docs/decision-log.md) | Verbindliche Entscheidungen und Begründungen |
| [AGENTS.md](AGENTS.md) | Gemeinsame Regeln für Entwicklungsagents |
| [Subagents.md](Subagents.md) | Rollen, Dateigrenzen und Integration |
