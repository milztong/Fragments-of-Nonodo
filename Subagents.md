# Subagents und Verantwortlichkeiten

Stand: 27. November 2026

Diese Datei beschreibt Rollen fuer aufgabenbezogene Subagents, keine dauerhaft
laufenden Prozesse. `AGENTS.md` enthaelt die gemeinsamen Arbeitsregeln.
Der Hauptagent startet nur die fuer den aktuellen Auftrag benoetigten Rollen;
die verfuegbare Parallelitaet richtet sich nach der jeweiligen Sitzung.

## Koordination durch den Hauptagent

Der Hauptagent klaert Ziele, weist exklusive Schreibbereiche zu, stimmt gemeinsame
Vertraege ab und integriert Ergebnisse. Er verantwortet zentrale Dokumentation,
Build-Verdrahtung und die abschliessende Uebergabe an den Nutzer.

Aktueller Schwerpunkt: ein kontinuierliches Rain-gegen-Lasswell-Duell mit echten
Sprites, korrekter Ausrichtung und Groesse sowie nachvollziehbaren Trefferkontakten.
Animation, Charaktercontent und unabhaengige Qualitaetspruefung sind dafuer die
bevorzugten parallelen Aufgaben. Andere Rollen werden nach Bedarf eingesetzt.

## 1. Kampfregeln und Spielablauf

- Bereich: `src/Game.Domain/`, `src/Game.Application/` und die gleichnamigen
  Projekte unter `tests/`.
- Verantwortet Matchaufloesung, vier Zeiger, Initiative, Kartenverbrauch, Effekte,
  Gegnerplanung, fachlichen Kampagnenzustand sowie Snapshot-/Replay-Vertraege.
- Liefert aufgeloeste Ergebnisse und Events an die Darstellung; kennt keine Sprites.
- Content liefert validierte Definitionen. KI darf den Kampagnenzustand nicht
  eigenstaendig veraendern.
- Naechster Bedarf: Regressionen verhindern und Aenderungen gemeinsamer
  Kampfvertraege pruefen. Neue Mechaniken nur bei konkretem Auftrag.

## 2. Kampfanimation und Sprites

- Bereich: Unity-Runtime-Dateien `Duel*.cs`, `FfbeCombatSpriteCatalog.cs`,
  `FfbeCardAnimationRecipeValidator.cs`, `SpriteSequencePlayer.cs`,
  `CombatSequence.cs`, `CombatChoreography.cs`, `CombatPresentationController.cs`
  sowie passende Animations-, Kamera-, VFX- und Audiokomponenten nach Zuweisung.
- Daten und Werkzeuge: `client/UnityClient/Assets/Resources/FFBECombat/`,
  `Assets/Resources/Sprites/Duel/Profiles/`,
  `Assets/Resources/Content/combat-character-sprites.json`,
  `Assets/Game/Editor/FfbeCombatTextureImporter.cs` und `scripts/ffbe_preview/`.
  Die `Assets/`-Pfade beziehen sich auf `client/UnityClient/`.
- Verantwortet Timeline, Spriteframes, Framezeiten, Root Motion, Kontaktanker,
  Figurenmassstab und Blickrichtung. Regelergebnisse werden nur dargestellt.
- Liefert Clip-IDs und visuelle Freigabe-Evidenz an den Content-Agent.
- Naechste Abnahme: Rain und Lasswell jeweils links und rechts; Bodenlinie,
  Waffen-Koerperkontakt und kontinuierliche Bewegung ueber Combo-Grenzen.

## 3. Charaktere, Karten und Decks

- Bereich: `src/Game.Content/`, `tests/Game.Content.Tests/`, Content-Schemas,
  `docs/content-catalog.md` und `docs/rain-card-pool-v0.1.md`.
- Unity-Daten: `Assets/Resources/Content/prototype-content.json` und
  `weapon-classes.json`; Content-Adapter nur nach exklusiver Zuweisung.
- Verantwortet stabile IDs, Charakterkatalog, Kartenwerte, Tags, Deckdefinitionen
  und Regelkarte-zu-Animationsrezept-Zuordnungen. Pro Karte exakt drei Quellclips.
- Besitzt Rezeptvertraege und Rezeptdaten, insbesondere `CardAnimationRecipes.cs`.
  Kontaktzeiten und Freigabestatus werden mit dem Animations-Agent abgestimmt.
  Quellenwahl allein ist keine visuelle Freigabe.
- Naechste Aufgabe: Freigabematrix fuer Rains 20 Karten, die verbleibenden
  18 Rezepte pruefbar vorbereiten; danach Lasswells eigenes Deck.

## 4. UI und Mobile UX

- Bereich: Unity-Runtime-Dateien `BattleScreenView.cs`, `BattleScreenModels.cs`,
  `BattleScreenLayoutAsset.cs`, `BattleText.cs`, `PlayerPlanDraft.cs`,
  `CampaignScreenView.cs`, `CampaignRouteLayout.cs`, `CampaignRouteProgress.cs`,
  `CampaignRunSummary.cs`, `CombatResponsiveLayout.cs`,
  `CombatPlaybackControlsView.cs`, `FfbeSpriteBrowserView.cs` und
  `Assets/Resources/UI/` sowie passende Layouttests.
- Verantwortet Touch-Planung, Kartenhand, Auswahl, Kampagnenoberflaeche, Safe Area
  und temporaere Wiedergabesteuerung. Die Kampfsequenz bleibt HUD-arm.
- Meldet Spielerabsichten; aendert keine Domain-Regeln oder Sprite-Timelines.
- Naechster Bedarf: Planen, Kampf, Belohnung und Fortsetzen auf mobiler
  Referenzaufloesung durchgaengig pruefen.

## 5. Lokale KI und Generierung

- Bereich: `src/Game.Generation/`, `src/Game.Generation.LocalAi/`,
  `tests/Game.Generation.Tests/`, `services/campaign_ai_worker/`,
  `services/weapon_ai_worker/`, Generierungs-Schemas und
  `docs/generative-content.md`.
- Verantwortet Anbieteradapter, lokale Modelle, Generierungsvertraege,
  Ergebnisvalidierung und Offline-Fallbacks.
- Arbeitet gegen Content-Vertraege. Keine generierten Schadenswerte, Regeln oder
  ausfuehrbaren Effekte; keine Aenderung des fachlichen Kampagnenablaufs.
- Unity-Adapter wie `UnityCampaignGenerationClient.cs` und
  `WeaponForgeGeneration.cs` nur nach exklusiver Zuweisung bearbeiten.
- Naechster Bedarf: Vertragskompatibilitaet und Fallbacks gezielt pruefen.
  Modellwechsel oder Trainingslaeufe brauchen einen konkreten Arbeitsauftrag.

## 6. Qualitaet und Integration

- Prueft unabhaengig Aenderungen, Regressionen, Build-Ergebnisse und den echten
  Spielablauf. Jeder Fachagent bleibt fuer die Tests seiner Aenderungen verantwortlich.
- Beginnt bei parallel geaendertem Code mit einem read-only Review. Testdateien
  oder Fehlerkorrekturen erst nach exklusiver Zuweisung bearbeiten.
- Trennt Logiktests, Unity-Tests und visuelle Beobachtungen im Ergebnisbericht.
- Fuer den Sprite-Slice den aktiven Duel-Pfad pruefen; alte Rig-Tests belegen dessen
  sichtbares Verhalten nicht. Visuelle Freigaben nicht aus Quellcode ableiten.

## Gemeinsame Dateien und Ressourcen

Unity-Runtime-Dateien liegen aktuell weitgehend im selben Ordner. Deshalb konkrete
Dateien zuweisen, nicht mehreren Agents pauschal den gesamten Runtime-Ordner.

Folgende Bereiche brauchen vor Schreibzugriff einen einzelnen Verantwortlichen:

- `BattlePrototypeController.cs`, `BattlePrototypeBootstrap.cs` und
  `CampaignPrototypeController.cs`: standardmaessig Integration durch Hauptagent.
- `CombatAnimationLabController.cs` und `CombatAnimationLabView.cs`:
  Animation und UI stimmen ihre Aenderungen ab; nur ein Schreiber zur selben Zeit.
- `DuelSpriteStageView.cs`: Animation besitzt die Buehne; UI-Bedarf vorher abstimmen.
- Content-/Generierungsadapter, gemeinsame PlayMode-Smoke-Tests, `.asmdef`,
  `.csproj`, `.sln`, Unity-Settings und zentrale Build-Skripte.
- Generierte Atlanten und zugehoerige Metadaten: ein Export-Verantwortlicher;
  Exporte nicht parallel zu Aenderungen ihrer Eingabedaten ausfuehren.
- Unity-Editor und gemeinsame Testausgaben: Laeufe koordinieren und Ergebnisse
  eindeutig zuordnen. Gemeinsame zentrale Dokumente integriert der Hauptagent.

## Auftrags- und Uebergabeformat

Jeder Auftrag nennt Ziel, relevante Dokumente, erlaubte Schreibdateien, nur lesbare
Abhaengigkeiten, betroffene Schnittstellen und konkrete Abnahmekriterien.
Unklare Dateieigentuemerschaft vor der Aenderung mit dem Hauptagent klaeren;
innerhalb des vereinbarten Umfangs selbststaendig arbeiten.

Die Rueckgabe enthaelt Ergebnis, geaenderte Dateien, Vertragsaenderungen,
tatsaechlich ausgefuehrte Pruefungen und offene Punkte. Keine fremden Aenderungen
zuruecksetzen. Der Hauptagent prueft die Integration und aktualisiert den
Projektstand; Subagents muessen nicht parallel dieselben Statusdokumente pflegen.

