# Technische Zielarchitektur

## Architekturprinzip

Das Projekt wird als modularer Monolith geplant. Der Regelkern kennt weder Unity
noch Netzwerk, Datenbank, Animationen oder generative KI.

Abhaengigkeiten zeigen immer nach innen:

```text
Unity Presentation --> Application --> Domain
Unity Content Adapter --> Game.Content --> Domain
Server API ---------> Application --> Domain
Infrastructure -----> Application
AI Infrastructure --> Campaign Application
AI Infrastructure --> Game.Generation --> Game.Content
```

## Geplante Module

### Game.Domain

- MatchState und PlayerState
- CampaignBlueprint und CampaignRun als Unity-unabhaengige Zustandsmaschine
- vier Positionszeiger
- Angriffs- und Verteidigungsvergleich
- Karten- und Statuseffekte
- Initiative und Rundenende
- deterministische Zufallsabstraktion
- keine Unity-Abhaengigkeiten

### Game.Application

- Match erstellen
- Plan einreichen
- beide Plaene sperren
- Runde aufloesen
- Verbindung wiederherstellen
- Match beenden
- Spieleransichten erzeugen

### Game.Contracts

- Commands
- CombatEvents
- serverseitige und clientseitige Datenvertraege
- versionierte Fehlercodes

### Kampagnendomaene

- `CampaignRun` mit Map-, Battle-, Reward-, Completed- und Failed-Phase
- validierter gerichteter, azyklischer `CampaignBlueprint`
- stabile Knoten-, Begegnungs-, Belohnungs-, Karten- und Waffeninstanz-IDs
- versionierter `CampaignRunSnapshot`
- Relikte
- Story-Fakten
- Schwierigkeitsbudget

Die ersten vier Punkte liegen im aktuellen modularen Monolithen in `Game.Domain` und
werden ueber `CampaignApplicationService` veraendert. Ein spaeteres separates
Campaign-Assembly ist erst sinnvoll, wenn Relikte, Story-Fakten und Generatoren das
Modul gross genug machen; bis dahin vermeiden wir eine kuenstliche Paketgrenze.

### Game.Content

- unveraenderlicher `CardCatalog` mit stabilen Definitions-IDs
- validierte `DeckDefinition`-Werte, die ausschliesslich Karten-IDs referenzieren
- deterministische Erzeugung konkreter `CardInstance`-Decks
- validierte Kampagnenblueprints und typisierte Karten-/Waffen-Reward-Referenzen
- validierte Encounter-Definitionen mit Gegnerklasse, Deck und lebenspunktgesteuerten
  Phasen
- Ruleset- und Content-Versionen
- anbieterunabhaengiger `WeaponGenerationRequest` mit validierten Bildgrenzen
- stabile `WeaponClassId`-Werte und ein versionierter `WeaponClassCatalog`
- `WeaponMechanicsCatalog` mit festen Klassenpassiven und Seltenheitsbudget
- getrennte, wiederverwendbare `WeaponRigProfile` fuer Unity und den Bild-Worker
- atomar geladener Waffenklassen-Katalog aus `Resources/Content/weapon-classes.json`
- zentraler `WeaponAnimationProfileCatalog`, der Profil-IDs auf Bewegungsfamilien abbildet
- keine Abhaengigkeit von Unity, JSON oder einem bestimmten Speichermedium

Der aktuelle `UnityGameContentLoader` ist ein Adapter am Rand des Systems. Er liest
die versionierte JSON-Datei aus Unity Resources, uebersetzt nur bekannte Angriffstypen
und Effektbausteine sowie Kampagnenknoten und uebergibt das Gesamtergebnis an
`GameContentCatalog`. Der Katalog validiert doppelte IDs, Deckreferenzen,
Reward-Karten, Reward-Waffenklassen und den vollstaendigen Kampagnengraphen atomar
vor Matchbeginn. Ein
spaeterer Server- oder Editoradapter kann denselben Katalog beliefern, ohne Domain-
oder Application-Code zu veraendern.

### Game.Presentation

- mobile Benutzeroberflaeche
- Hand und Feldinteraktion
- Darstellung von PlayerViews
- keine direkte Aenderung des MatchState

Im aktuellen Unity-Vertical-Slice sind diese Aufgaben bewusst getrennt:

```text
BattlePrototypeController     koordiniert Application und View
CampaignPrototypeController   koordiniert Run, Kartenbildschirm und Kampfuebergang
CampaignScreenView            rendert Start, Kampagnenkarte und Belohnungsauswahl
WeaponForgeController         koordiniert Auswahl, lokale Generierung und Bestaetigung
WeaponForgeScreenView         rendert Schmiedesteuerung und temporaere PNG-Vorschau
LocalWeaponForgeClient        spricht nur den loopback-gebundenen Bild-Worker an
PlayerPlanDraft               verwaltet nur den noch nicht eingereichten Plan
BattleScreenView              rendert mobile UI und meldet Touch-Absichten
CombatSequenceCompiler        analysiert die gesamte Runde und markiert Kombos
CombatComboSignatureLibrary   erkennt exakte Angriffsmuster und vergibt Phrasenrollen
CombatPresentationController  spielt die fertige Kampfsequenz ab
CombatCameraRig               steuert Fokus, Zoom, Shake und Parallax-Tiefe
CombatVfxCatalog              waehlt reine Effektprofile aus dem Kampfkontext
CombatVfxDirector             spielt einen vorab erzeugten Effekt-Pool ab
CombatEffectCueFactory        uebersetzt Domain Events in visuelle Kartenhinweise
WeaponCombatResolver          wertet typisierte Waffenaffixe nur nach echten Treffern aus
WeaponCardSynergyDefinition   verknuepft Karten-Tags mit genau einem Waffeneffekt
CombatEffectVfxDirector       spielt gepoolte Karten- und Waffenaffix-VFX ab
CombatStatusView              projiziert Statusstapel ueber die beiden Figuren
WeaponCombatText              erzeugt gemeinsame UI-Texte aus Waffenprofilen
CardTagText                   erzeugt gemeinsame, lokalisierte Karten-Tag-Texte
WeaponVisualCatalog           liefert validierte Standardwaffen je Klasse/Archetyp
WeaponVisualRenderer          rendert Fallback oder Sprite auf demselben WeaponSocket
WeaponVisualAssetImporter     validiert Manifest und PNG als nicht vertrauenswuerdig
WeaponVisualFileLoader        begrenzt Waffenpakete auf sichere lokale Dateinamen
CombatAudioCatalog            uebersetzt Beats in austauschbare Sound-Cues
CombatAudioDirector           spielt Sounds ueber einen kleinen AudioSource-Pool
CombatHudView                 zeigt Ereignisse synchron zur Animation
CombatPlaybackControlsView    meldet temporaere Pause- und Tempo-Absichten
CombatAnimationLabController  koordiniert isolierte Animationsvorschauen
CombatPreviewScenarioFactory  erzeugt gueltige Vorschauen ueber echte Regeln
EnemyPlanStrategy             erzeugt Gegnerplaene aus freigegebenem Verlauf
EncounterPhaseTransition      reine Praesentationsdaten fuer Boss-Transformationen
BossMotionCatalog             waehlt rein visuelle Phase-2-Signaturangriffe
```

`CampaignPrototypeController` ist der aeussere Ablaufkoordinator. Er startet fuer
einen Battle-Knoten einen kampagnenspezifisch konfigurierten
`BattlePrototypeController` und uebergibt ihm das aktuelle Run-Deck. Das Match meldet
nur versionierte Archive und das Kampfergebnis zurueck. Kampagnenregeln gelangen
dadurch weder in die Battle-View noch in die Animationen.

Die Waffenschmiede ist ein eigener vertikaler Ablauf neben der Kampagne. Ihr Controller
kennt weder Matchregeln noch Belohnungslogik. Der HTTP-Adapter erzeugt lediglich einen
`WeaponForgeDraft`; Vorschau und dauerhafte Installation sind getrennte Schritte. Der
Spieler waehlt einen erlaubten Build getrennt vom Bildauftrag. Der Entwurf bindet
diesen Schluessel erst clientseitig an den bestaetigten Kandidaten; der lokale
Bildworker erhaelt weiterhin keine Kampfwerte. Nur
`GeneratedWeaponVariantRegistry` darf bestaetigte Bytes in ihren Paketbereich schreiben
und den persistenten Katalog erweitern. Dadurch bleibt Abbrechen nebenwirkungsfrei und
ein spaeterer Wechsel des lokalen Bildmodells beruehrt weder UI noch Kampagnendomain.

Gegnerplanung wird ueber `IEnemyPlanStrategy` gekapselt. Ihr Kontext enthaelt nur die
Rundennummer und bereits im Replay aufgedeckte Angriffe aus abgeschlossenen Runden.
Der aktuelle Spielerplan, Handkarten und verdeckte Felder sind nicht Teil dieses
Vertrags. `Training`, `Adaptive` und `Combo` bleiben deterministisch; identischer
Kontext erzeugt deshalb immer denselben Plan und kann reproduzierbar getestet werden.

Die aktive `EncounterPhaseDefinition` wird ausschliesslich aus der unveraenderlichen
Encounter-Definition und den bereits gespeicherten gegnerischen Lebenspunkten
abgeleitet. Sie ist deshalb kein zusaetzlicher Speicherzustand. Nach einer komplett
aufgeloesten und abgespielten Runde erkennt der Battle-Controller einen Wechsel,
meldet ihn der View als Phasenbanner und waehlt ab der naechsten Planungsphase die zur
Phase gehoerende Gegnerstrategie. Kampfregeln und Animation bleiben davon getrennt.

`EncounterPhaseTransitionCatalog` waehlt aus der bereits entschiedenen Phase ein
unveraenderliches `PhaseTransitionProfile`. Dieses Profil enthaelt ausschliesslich
Farben, Dauern, Kamerazoom und Augenpulszahl. Der `CombatAnimationDirector` spielt es
nach dem letzten Combat Beat und vor dem Ausblenden derselben Vollbildbuehne ab. So
bleiben Kamera, Stickfigure-Rig, Aura, Audio und Text synchron, ohne dass
bossbezogene Bedingungen in der allgemeinen Animationsroutine verteilt werden.
Das Animation Lab kann dieselbe Transition als zustandslose Vorschau mit leerer
Combat-Sequenz starten. Dadurch bleibt die echte Kampagnenintegration unveraendert,
waehrend Timing und Wirkung der Transformation schnell pruefbar sind.

Nach dem Wechsel konfiguriert der Battle-Controller die aktive Gegnerphase erneut aus
Encounter und Lebenspunkten. Der `CombatAnimationDirector` stellt daraus Aura und
Augenlicht bei jedem Buehnenaufbau wieder her; auch ein geladener Spielstand braucht
deshalb keinen zusaetzlichen visuellen Phasenzustand. `BossMotionCatalog` legt fuer den
Dark Mage in dieser Phase eigene Namen, Bewegungsarten, Timings und Trefferwirkung
fest. Diese Profile lesen nur bereits entschiedene Combat Beats und koennen weder
Schaden noch Initiative oder Positionszeiger veraendern.

Der `CombatPresentationController` ist die Austauschgrenze zum Vollbild-Kampfmodus.
Vor dem ersten Bild der Kampfanimation loest der Application Layer die komplette Runde
deterministisch auf. Der `CombatSequenceCompiler` analysiert alle `ResolutionSteps`,
erkennt zusammenhaengende Trefferketten desselben Angreifers und waehlt passende
Opener-, Folgeangriff-, Finisher- oder Kontervarianten. Erst danach spielt der
`CombatAnimationDirector` diese fertige Sequenz ab. So koennen Tempo, Kamera und
Bewegungsuebergaenge den gesamten Kampf beruecksichtigen, ohne die Regeln zu beeinflussen.

Exakte, besonders wichtige Angriffsmuster koennen zusaetzlich durch die
`CombatComboSignatureLibrary` eine benannte Signatur und eine Phrasenrolle pro Beat
erhalten. Das Bewegungsprofil entscheidet anschliessend, ob die ausgeruestete
Waffenklasse diese Signatur unterstuetzt. Fehlt ein passendes Profil, bleibt die
normale Opener-/Folgeangriff-/Finisher-Auswahl aktiv. Dadurch erzeugt beispielsweise
`Leicht x5` beim Einhandschwert eine handgebaute Rush-, Launcher-, Luft- und
Bodenfolge, waehrend Stab und Grossschwert ohne Sondercode ihre modularen Bewegungen
behalten.

Ein Signatur-Beat kennt neben seiner eigenen Phrasenrolle auch die Rolle des
folgenden Beats. Der Praesentations-Layer kann dadurch eine gekoppelte Zielpose ueber
die Beat-Grenze halten. Ein Launcher laesst das Ziel beispielsweise bis zur
Luftfolge angehoben, statt es zwischen beiden Treffern fuer ein Bild auf den Boden
zurueckzusetzen. Die gemeinsamen Buehnenverschiebungen bleiben pro Signaturprofil
konfigurierbar, damit lange Ketten nicht aus dem sichtbaren Kampfraum driften.

Ein einzelner Regelangriff darf innerhalb seiner Strike-Phase aus mehreren rein
visuellen Waffenschwuengen bestehen. `CombatSwingTimeline` zerlegt dafuer den
normalisierten Fortschritt eines Beats in kontinuierliche, abwechselnde Hiebe; das
Bewegungsprofil legt deren Anzahl datengetrieben fest. Beim Einhandschwert verwendet
ein leichter Angriff aktuell drei schnelle Schwuenge. Contact, Hit Stop, Schaden,
Konter, Initiative und Positionszeiger werden trotzdem nur einmal fuer den bereits
aufgeloesten Beat verarbeitet. Andere Angriffstypen und Waffenprofile behalten ihren
eigenen Wert und koennen spaeter ohne Aenderung der Kampfregeln erweitert werden.

`CombatDuelTimeline` erweitert diese Schwungabtastung um die gemeinsame Darstellung
beider Figuren. Sie liefert pro Teilschlag einen Zielreaktionspuls, eine
Kontaktbetonung und eine wechselnde Reaktionsrichtung. Der Director wendet diesen
Frame gleichzeitig auf Angreifer und Verteidiger an. Explizite Launcher-, Luft- und
Bodenphrasen behalten Vorrang, damit ihre handgebauten Zielposen nicht durch die
allgemeine Duellreaktion ersetzt werden. Auch diese Kopplung konsumiert nur den
fertigen Beat und besitzt keine Regelautoritaet.

Diese Logik gehoert zum Legacy-Player und wird nicht zur finalen Duellarchitektur
ausgebaut. `DuelV2TimelineCompiler` arbeitet eine Ebene hoeher: Er konsumiert die
vollstaendige `CombatSequence` und erzeugt vor der Wiedergabe Entrance, Exchanges und
Settle als einen kontinuierlichen Zeitstrahl. Jeder `DuelV2Cue` speichert fuer beide
Spieler Eingangs- und Ausgangspose sowie Start- und Endposition. Der folgende Cue muss
exakt an diesen Zustand anschliessen; ein implizites Idle oder Home existiert innerhalb
der Runde nicht. Mehrere visuelle Kontakte duerfen weiterhin genau ein Regelergebnis
darstellen. Die aktuelle codebasierte `DefaultDuelV2MotionLibrary` ist nur der erste
Adapter fuer den Vertical Slice und entspricht dem Vertrag der spaeteren
ScriptableObject-basierten, gepaarten Motion Assets.

Der zugehoerige neue Renderer wird ausserhalb des UI-Canvas aufgebaut: zwei dauerhafte
Weltfiguren, eine orthografische Duellkamera und ein separates HUD-Canvas. Dadurch
werden Root Motion, Abstand, Spruenge und Kamerafahrt nicht mehr als RectTransform-
Korrekturen modelliert. Der bisherige Player bleibt bis zur visuellen Abnahme des
Vertical Slice als Legacy-Fallback erreichbar.

Pause und Wiedergabetempo gehoeren ebenfalls ausschliesslich zu dieser
Praesentationsgrenze. `CombatPlaybackControlsView` bleibt waehrend normaler Beats
unsichtbar und meldet nach einer Beruehrung nur Absichten. Der
`CombatAnimationDirector` haelt daraufhin seine unskalierte Animationszeit und den
eigenen Audio-Pool an oder wechselt auf eine im Style-Asset konfigurierte Tempostufe.
Der bereits aufgeloeste Matchzustand, Combat Beats und Positionszeiger werden dabei
weder angehalten noch neu berechnet. Ohne weitere Eingabe verschwindet das Overlay
automatisch; im pausierten Zustand bleibt Fortsetzen erreichbar.

Innerhalb einer Kombo behalten beide Figuren ihre fortgeschriebene Buehnenposition.
Dadurch wirkt eine Angriffskette wie ein kontinuierliches Gefecht statt wie mehrere
isolierte Clips. Ein `AttackCountered` loest unter anderem Augenblitz, Kontakt-Flash,
Rueckstoss und Initiative-Uebergabe aus. MatchState, Schaden und Zeiger stehen zu diesem
Zeitpunkt bereits fest.

`CombatChoreographyFactory` uebersetzt die bereits entschiedenen Domain Events in
reine Praesentationsdaten. `CombatEffectCueFactory` bildet dabei BonusDamage,
Healing, LifeSteal und Shield auf unveraenderliche visuelle Hinweise ab; auch sie
berechnet keine Wirkung erneut. Das aktuelle
`DuelSpriteEffectVfx` rendert diese Hinweise sowie Critical, Bleed und Poison als
gepoolte Welt-Sprites. Es besitzt keine Regellogik und veraendert weder Cue noch
Matchzustand. Seine Darstellung wird aus absoluter Timeline-Zeit berechnet, damit
Pause, Tempo, Replay und spaeteres Scrubbing denselben Zustand ergeben. Heilungs-,
Lebensraub- und Statuseffekte duerfen mit konfigurierbarer Dauer ueber die aktuelle
Cue-Grenze hinauslaufen. `DuelSpritePreviewPlayer` verlaengert dafuer nur sein
Praesentationsende bis zum letzten VFX-Ausklang; die fachliche Timeline bleibt
unveraendert.

Das aktuelle
`DuelSpriteActor` besitzt genau einen Renderer fuer das vollstaendige Koerper-Sprite
und einen zweiten Renderer fuer die austauschbare Waffe. `DuelSpriteClip` besteht aus
diskreten `DuelSpriteFrame`-Eintraegen; jeder Eintrag enthaelt Koerperbild, Bildversatz,
Waffen-Griffpunkt, Waffenwinkel und Zeichenebene. Es gibt keine Transform-Bones oder
separaten Gliedmassen. `IDuelSpriteLibrary` trennt Clip-Auswahl und Wiedergabe von den
konkreten Bildern. `DuelStickSpriteFactory` ist zugleich der autoritative Generator fuer
die klassische Swordsman-Basissilhouette und der sichere Entwicklungs-Fallback fuer
fehlende Posen anderer Klassen. Der Swordsman umgeht deshalb bewusst sein altes
authorbares PNG-Sheet; der Dark Mage kann weiterhin aus seinem Sheet geladen werden.
Beide Quellen liefern denselben `DuelSpriteFrame`-Vertrag und koennen ohne Aenderung an
Timeline oder Regeln ausgetauscht werden.
`DuelSpriteFrameProfileCatalog` laedt die authorierbaren Griffpunkte, Winkel und
Zeichenebenen pro Pose aus JSON-Profilen. Der `Weapon Socket` bewegt sich mit diesen
Metadaten; das eigentliche Waffen-Sprite bleibt ein Kindobjekt und richtet seinen bereits
validierten `GripPivot` am Socket aus. Dadurch lassen sich Schwert und Stab unabhaengig von
Koerperbild, Timeline und Regelcode korrigieren.
`DuelRootMotionProfileCatalog` trennt ausserdem den Weg zwischen zwei bereits durch die
Timeline festgelegten Buehnenpositionen von deren Endzustand. JSON-Kurven bestimmen fuer
Angreifer und Verteidiger getrennt, wann sie innerhalb eines Cues vorstossen, kurz halten,
zurueckweichen oder ueber das Ziel hinausschiessen. Fehlende oder ungueltige Profile fallen
auf eine sichere Smoothstep-Bewegung zurueck. Diese Kurven duerfen weder Start- und
Endpositionen noch Kontakte oder Regelergebnisse veraendern.
`DuelSpriteMotionProfileCatalog` waehlt dazu passend synchronisierte Posefolgen fuer
Angreifer und Verteidiger anhand eines stabilen Motion-Praefixes. Beide Folgen muessen
dieselbe Framezahl besitzen und ausschliesslich bekannte Ganzkoerperposen referenzieren;
andernfalls verwendet die Sprite-Bibliothek ihre sichere Standardsequenz. Dadurch koennen
weitere Angriffe und Waffenklassen ueber Content ergaenzt werden, ohne den Player zu
verzweigen. Optional schraenkt ein Profil seine Posefolge auf eine Charakterklasse ein;
bei gleichem Praefix hat der klassenspezifische Eintrag Vorrang vor dem allgemeinen
Fallback. So teilen Swordsman und Dark Mage Timing sowie Regelergebnis eines
Klassenangriffs, ohne dieselbe sichtbare Bewegung verwenden zu muessen.
Jede Seite kann zusaetzlich ein positives Zeitgewicht pro Frame angeben. `DuelSpriteClip`
normalisiert die Gewichte auf die vom Cue vorgegebene Dauer und waehlt damit nur das
sichtbare Ganzkoerperbild. Kontaktmarker und Root Motion werden weiterhin aus dem Cue
beziehungsweise ihrem eigenen Profil gelesen. Der leichte Dreifachschlag nutzt zwoelf
solche Bildplaetze; wiederholte Posen koennen spaeter einzeln durch neue Zwischenbilder
ersetzt werden, ohne die Abspiellogik zu aendern.
Ein `EncounterPhaseTransition` wird vom Ganzrunden-Compiler als eigener
`PhaseTransition`-Cue zwischen Entrance und erstem Kampf-Beat eingefuegt. Das dazu
gehoerende gepaarte Sprite-Profil beschreibt ausschliesslich die Posen beider Figuren;
Fokus-, Surge- und Reveal-Dauern sowie Aura-, Augen-, Veil- und Kamerawerte stammen aus
den vorhandenen Praesentationsdaten. Der Sprite-Player darf diesen Cue darstellen und
den entfesselten Look bis zum Sequenzende halten, aber weder Lebenspunkte noch Phase
oder Initiative veraendern. Hauptkampf und Animation Lab verwenden denselben Pfad.
Ein bereits aktiver `EnemyPhase`-Hinweis fuegt keinen Transformations-Cue erneut ein.
Er aktiviert stattdessen ab dem Entrance den persistenten Phase-2-Look und erlaubt der
Motion Library, ausschliesslich Angriffe von Spieler zwei auf die Boss-Signaturfamilie
abzubilden. Abgrundsalve, Rissimpuls, Sternenlose Lanze und Weltenfinsternis besitzen
eigene Motion-IDs; Posefolgen und Root-Motion-Kurven liegen in den bestehenden
versionierbaren JSON-Profilen. Konter und Blocken behalten immer ihre allgemeinen
Bewegungen, damit das bereits entschiedene Regelergebnis visuell eindeutig bleibt.
`WeaponVisualSpec` kapselt Waffenklasse,
Darstellungsgrenzen, Griffpunkt, Farben, Trail und ein optionales Sprite.
Der Waffenrenderer des Sprite-Akteurs kann Platzhalter oder ein validiertes generiertes
Waffenbild austauschen, ohne Koerperframes neu zu authoren.
`WeaponVisualLoadout` bildet die zwei fuer einen Kampf ausgewaehlten Visuals als
unveraenderlichen Vertrag ab. Der Battle-Controller validiert das Loadout gegen die
tatsaechlichen Charakterklassen und uebergibt es explizit an die Praesentation. Damit
  nutzen Hauptkampf und Animationslabor denselben Sprite-Waffenpfad; ein spaeterer
  Inventarbildschirm muss weder Framebibliothek noch Timeline-Player kennen.
Generierte Waffen gelangen ausschliesslich ueber den versionierten
`WeaponVisualAssetManifest`-Vertrag in diese Darstellung. Der Importadapter begrenzt
Manifest- und PNG-Groesse vor dem Dekodieren, prueft Transparenz und Bildinhalt und
liefert bei jedem Fehler einen typisierten Status mit Standardwaffe. Das erfolgreiche
Importergebnis besitzt den geladenen Unity-Speicher und gibt ihn explizit wieder frei.
Weder Dateizugriff noch KI-spezifische Daten gelangen in Domain oder Application.

`SwordMotionCatalog` und `DarkMageMotionCatalog` waehlen aus Klasse, Angriffstyp,
Combo-Position und Animationsvariante ein reines Praesentationsprofil. Ein Profil
enthaelt Bewegungsart, Timing, Reichweite, Buehnenfortschritt, Trefferstaerke, Hit
Stop und die rein visuelle Schwungzahl. Der Dark Mage nutzt dabei Distanzprojektile,
waehrend der Swordsman den Abstand physisch schliesst. Dadurch koennen spaetere
Klassen und Waffen eigene Movesets bereitstellen, ohne `CombatResolver`, Combat
Events oder Sequenzlogik zu veraendern.

Das `Combat Animation Lab` ist ein separates Entwicklerwerkzeug und besitzt einen
eigenen `CombatPresentationController`. Seine Szenarien werden durch einen temporaeren
Matchlauf im Application Layer entschieden. Einzelangriffe sind lediglich Ausschnitte
dieses gueltigen Ergebnisses; Konter und Schaden werden nicht im Lab nachgebaut. Das
Lab kann deshalb Animationen abbrechen, wiederholen und beschleunigen, ohne den aktiven
MatchState oder dessen UI zu veraendern.
Neben Transformationen kann es eine vollstaendige Phase-2-Bosskombo isoliert starten,
damit persistenter Look und Signaturangriffe ohne Kampagnenfortschritt pruefbar sind.
Vier weitere Lab-Szenarien erzeugen BonusDamage, Healing, LifeSteal und Shield ebenfalls
ueber temporaere echte Matches. Fuer Heilung und Lebensraub beginnt die Vorschau mit
einem reduzierten, aber gueltigen Lebenspunkte-Snapshot.

Die Sprite-Bibliothek enthaelt klar getrennte Lead- und Rear-Schrittframes fuer beide
Klassen. Entrance und leichter Dreifachschlag wechseln diese vollstaendigen Koerperbilder;
die Root-Motion bestimmt weiterhin nur den Buehnenweg. Laufbewegung bleibt damit
diskreter Ganzkoerper-Content und fuehrt kein Rig wieder ein. `DuelSpriteFrame` traegt
zusaetzlich einen spiegelbaren Koerper-Kontaktanker. Waffen-Griffpunkte, Winkel und
Kontaktanker werden weiterhin pro Frame authoriert, damit spaetere Waffenklassen ohne
Player-Sondercode ergaenzt werden koennen.

Das `CombatCameraRig` arbeitet als virtuelle Kamera auf der aufloesungsunabhaengigen
UI-Kampfbuehne. Es skaliert und verschiebt nur die Darstellung. Eine ferne und eine
nahe Hintergrundebene folgen dem Fokus mit unterschiedlichen Faktoren und erzeugen
Parallax-Tiefe. Treffer-Shake wird additiv auf den aktuellen Bildausschnitt gelegt;
Figurenpositionen und Choreografiedaten bleiben dadurch unveraendert.

`CombatVfxCatalog` leitet Farbe, Groesse und Partikelanzahl ausschliesslich aus der
bereits feststehenden Choreografie und dem Bewegungsprofil ab. `CombatVfxDirector`
erzeugt beim Aufbau der Kampfbuehne einen festen Pool aus UI-Effekten und verwendet
diese Objekte fuer alle weiteren Angriffe erneut. Dadurch erzeugen Combos keine
kurzlebigen GameObjects und vermeiden spaetere Garbage-Collection-Ruckler auf Mobilgeraeten.
`CombatEffectVfxDirector` folgt demselben Pooling-Muster fuer Schildsegmente,
Bonusschadensimpuls, gruene Heilpartikel und den Lebensraub-Transfer. Ein Schildblock
besitzt eine eigene Abwehrreaktion und darf nicht als Treffer animiert werden.

Die Audioebene folgt demselben Muster. `CombatAudioCatalog` bestimmt nur abstrakte
Sound-Cues und liest Routing, Lautstaerke und Pitch aus dem
`CombatAudioSettingsAsset`. `CombatAudioDirector` verwendet einen dort konfigurierten
kleinen AudioSource-Pool und waehlt Clip-Varianten pro Cue der Reihe nach. Solange kein
importierter Clip hinterlegt ist, erzeugt `CombatAudioClipLibrary` deterministische
Prototypklaenge zur Laufzeit. Professionelle Audiodateien, Mixanpassungen oder weitere
Varianten veraendern dadurch weder Animations- noch Regellogik.
Die Kampfpose-Vorschau kann jeden Cue und jede importierte Variante direkt abspielen.
Der dafuer notwendige Zugriff auf Unitys interne EditMode-Audiovorschau ist vollstaendig
im Editor-only-Adapter `CombatAudioPreviewPlayer` gekapselt; ein API-Wechsel kann damit
nicht in Runtime-Code oder Builds durchsickern.

`CombatHudView` erhaelt zu Sequenzbeginn einen unveraenderlichen Lebenspunkte-Snapshot
und zeigt danach die bereits erzeugten `ResolutionSteps` zeitlich passend an. Der
Lebenspunktebalken interpoliert erst beim sichtbaren Treffer bis zum im `DamageDealt`
enthaltenen Endwert und danach bei Heilung bis zum Wert aus `HealthRestored`.
Kartenname, Angriffs- und Verteidigungsposition sowie Combo-Index
stammen ebenfalls aus der fertigen Sequenz; die HUD besitzt keinen Schreibzugriff auf
den `MatchState`.

### Game.Animation

- Ganzkoerper-Stickfigure-Spriteclips
- Waffen-Animationssets
- CombatEvent-Playback
- VFX, Audio, Kamera und Hit Stop
- Animationen zeigen Ergebnisse, berechnen sie aber nicht

### Game.Infrastructure

- lokales Speichern
- Netzwerkadapter
- Serverkommunikation
- Inhaltsladen und Cache
- Telemetrie

### Game.Generation

- persistierte Zustandsmaschine fuer Waffen-Generierungsjobs
- atomarer Job-Store mit Queue-Claim und ablaufender Worker-Lease als Port
- Ports fuer Moderation, Kostenreservierung, Bildanbieter, Validierung und Assetstore
- anbieterunabhaengiger Kampagnen-Workflow mit genau einem Reparaturversuch
- Compiler fuer untrusted Kampagnenentwuerfe und garantierter statischer Fallback
- KI-Belohnungen referenzieren nur bekannte Vorlagen; Mechanik wird aus dem Katalog kopiert
- anbieterunabhaengige Timeouts und stabile Fehlercodes
- keine Unity-, HTTP-, Datenbank- oder Anbieterabhaengigkeit
- keine Aenderung von Karten, Schaden oder Kampfregeln

### Game.AI.Infrastructure

- Kampagnentext-Generierung
- Waffenbild-Generierung
- Moderation
- Ergebnisvalidierung
- Anbieteradapter
- keine direkte Abhaengigkeit der Game.Domain

Der Generierungsanbieter wird erst in `Game.AI.Infrastructure` adaptiert. Er erhaelt
einen bereits validierten `WeaponGenerationRequest` aus `Game.Content` und darf daraus
einen providerspezifischen Prompt bauen. API-Schluessel, Modellnamen, Moderation,
Timeouts und Kostenlimits bleiben ausserhalb des Vertrags. Das erzeugte Paket muss
anschliessend unabhaengig vom Anbieter durch den bestehenden Waffenimporter laufen.
Der Adapter implementiert dabei nur die Ports von `Game.Generation`; der Workflow
kennt weder HTTP noch SDKs oder API-Schluessel. Persistenz und Queue werden gemeinsam
ueber einen dauerhaften Job-Store angebunden, damit Einreihen, Revisionen und
Worker-Leases nicht zwischen mehreren Technologien auseinanderfallen.

## Zentrale Datenobjekte

### MatchState

```text
MatchId
RulesetVersion
ContentVersion
Phase
RoundNumber
InitiativePlayerId
RoundStartingPlayerId
Player1State
Player2State
RandomState
Revision
```

### PlayerState

```text
Health
Deck
Hand
MaximumHandSize
DiscardPile
ShuffleState
StatusEffects
SuccessfulWeaponHits
AttackQueue[5]
DefenseQueue[5]
AttackCursor
DefenseCursor
HasSubmittedPlan
```

### CardDefinition und CardInstance

Eine CardDefinition beschreibt die unveraenderliche Karte. Eine CardInstance ist
die konkrete Karte in einem Match und besitzt eine eigene InstanceId sowie
temporaere Modifikatoren. Die Definition enthaelt eine unveraenderliche Liste aus
`CardEffectDefinition`-Werten. Der bisherige `Damage`-Wert bleibt als abgeleitete
Summe erhalten und ist keine zweite Quelle der Wahrheit.

### Commands und Events

Clients senden Absichten statt fertiger Zustaende:

```text
SubmitPlan
ForfeitMatch
RequestReconnect
```

Die Domain erzeugt nachvollziehbare Ereignisse:

```text
AttackRevealed
DefenseRevealed
AttackCountered
CardEffectApplied
DamageDealt
WeaponEffectApplied
StatusEffectApplied
StatusEffectTriggered
InitiativeChanged
RoundEnded
MatchEnded
```

Die Ereignisliste ist die einzige Quelle fuer Kampfanimationen und Replays.

`ContentVersion` ist ein eigener unveraenderlicher Domain-Wert und wird bei der
Matcherstellung zwingend gesetzt. Sie stammt aus dem bereits validierten
`GameContentCatalog`; UI und Kampfaufloesung koennen sie danach nicht austauschen.
Damit ist die Grundlage fuer reproduzierbare Speicherstaende und Replays gelegt.

## Speichern, Fortsetzen und Replay

Ein Speicherstand ist kein serialisierter Objektgraph. `MatchSnapshot` ist ein
expliziter, unveraenderlicher Vertrag mit eigener `FormatVersion`. Er enthaelt nur
primitive Zustandswerte und stabile IDs: Phase, Runde, Initiative, Lebenspunkte,
Rundenstarter, vier Zeiger, Kartenreihenfolge in allen drei Zonen, Waffenprofil,
erfolgreicher Trefferzaehler, Statusstapel sowie die gesetzten Plaene. Version 7 fuegt
den Trefferzaehler und die Statusstapel hinzu; v5 und v6 werden sicher mit leerem
Statuszustand migriert. Der Rundenstarter bleibt waehrend der Aufloesung unveraendert und ist damit
von der durch Konter wechselnden Initiative getrennt. `MatchState` leitet den Starter
der Folgerunde selbst als Gegenspieler ab; UI und Application Layer koennen diese Regel
nicht ueberschreiben.
Kartendefinitionen werden nicht dupliziert. Beim Laden loest der passende
`GameContentCatalog` ihre IDs wieder auf und lehnt eine abweichende `ContentVersion`
ab. Anschliessend prueft die Domain erneut ihre Invarianten.

`PlayerDeckState` zieht bei Bedarf zuerst den Rest des Nachziehstapels, mischt danach
den kompletten Ablagestapel mit einem deterministischen Fisher-Yates-Verfahren und
setzt den Zug fort. Der kleine PRNG-Zustand liegt im Deck-Snapshot. Dadurch produziert
ein geladener Spielstand dieselbe Kartenreihenfolge wie ein ununterbrochener Lauf;
globale Zufallsquellen und Unitys Zufallszustand bleiben ausserhalb der Domain.
`PlayerState` uebergibt das aktuell gueltige Handlimit an jeden Kartenzug. Der
Deckzustand entfernt nur so viele Karten, wie noch freie Handplaetze vorhanden sind;
alle weiteren Karten verbleiben in identischer Reihenfolge im Nachziehstapel. Dadurch
kann ein spaeterer Effekt das Handlimit kontrolliert veraendern, ohne die Decklogik zu
duplizieren.

Der Replay-Verlauf ist davon getrennt. Jeder tatsaechlich aufgeloeste
`ResolutionStep` wird als `ResolutionStepSnapshot` mit geordneten Combat Events
aufgezeichnet. Angriffe enthalten darin alle fuer die Darstellung erforderlichen
Werte. Ein Replay kann deshalb wieder in `ResolutionStep`-Objekte fuer den
`CombatSequenceCompiler` ueberfuehrt werden, darf aber niemals verwendet werden, um
den MatchState nachtraeglich zu berechnen.

```text
MatchArchive v1
|- MatchSnapshot v7       -> Fortsetzen des Spiels
`- RecordedResolution[]   -> Animation und Replay
```

`MatchApplicationService` fuehrt den Ereignisverlauf ueber ein separates
`IMatchReplayRepository` und exportiert/importiert vollstaendige `MatchArchive`-
Pakete. Der Unity-Adapter uebersetzt diese Pakete in lesbares JSON und speichert sie
in validierten Slots unter `Application.persistentDataPath/Saves`. Der Schreibvorgang
verwendet eine temporaere Datei und beim Ueberschreiben eine Sicherungskopie. Ist die
primaere Datei unlesbar, versucht der Adapter automatisch die letzte Sicherung.

Der Battle-Controller speichert nur an fachlich stabilen Grenzen: nach einem neuen
Match, nach der vollstaendigen Rundenaufloesung, nach dem Start der naechsten Runde
sowie beim Pausieren oder Beenden der App. Die Kampfsequenz ist reine Praesentation:
Die Runde wird zuerst deterministisch abgeschlossen und gespeichert, danach wird der
bereits feststehende Ereignisstrom animiert. Ein Neustart waehrend einer Animation
setzt deshalb am konsistenten Rundenende fort und versucht nicht, einen visuellen
Zwischenframe zu rekonstruieren.

Beim App-Start bleibt ein vorhandener Continue-Slot unangetastet. Der Controller
zeigt zunaechst ein frisches Vorschaumatch und bietet `FORTSETZEN` an. Erst die
explizite Auswahl laedt das Archiv, loest Karten-IDs ueber den aktuellen validierten
`GameContentCatalog` auf und baut den sichtbaren Plan aus dem Snapshot wieder auf.
Alternativ ersetzt `MATCH NEU STARTEN` den Slot bewusst; die Planungssteuerung bleibt
bis zu dieser Auswahl gesperrt, damit keine beilaufige Eingabe den alten Stand
ueberschreibt.
Noch nicht bestaetigte Teilbelegungen sind ein kurzlebiger UI-Entwurf und gehoeren
nicht zum Domain-Snapshot. Die UI kennt weiterhin keine JSON- oder Dateidetails.

Ein Kampagnen-Slot verwendet denselben atomaren Dateiadapter, aber einen eigenen
versionierten Vertrag:

```text
CampaignArchive v1
|- CampaignRunSnapshot v5  -> Deck, Waffenvarianten, Builds, Content-Variante und Ausruestung
`- MatchArchive v1?        -> nur waehrend der Battle-Phase
```

Version 5 des Run-Snapshots speichert pro Waffe nur Instanz-ID, Waffenklassen-ID,
Visual-Asset-ID, Anzeigename, Seltenheit und einen erlaubten Build-Schluessel.
Fehlt der Schluessel in einem bestehenden v4-Speicherstand, wird sicher `power`
verwendet. Unity-Objekte, Bilddaten und Dateipfade
bleiben aus der Domaene ausgeschlossen. Alte v1-Run-Snapshots werden im JSON-Adapter
einmalig auf das sichere Trainingsschwert migriert; v2-Waffen erhalten die Seltenheit
`Common`. v1 bis v3 besitzen keine dynamische Content-Variante. Beim naechsten
Speichern werden sie als v5 geschrieben.
Ein Waffenwechsel ist nur in der Kartenphase erlaubt und wird wie jede andere
Kampagnenmutation sofort ueber den Application Service persistiert.

Die Seltenheit skaliert ausschliesslich das autoritative Budget des gewaehlten Builds;
sie veraendert keine Animationsprofile. `VisualAssetId` unterscheidet mehrere visuelle
Varianten derselben Waffenklasse; dadurch kann ein spaeter generiertes Bild denselben
Inventar- und Ausruestungspfad wie ein eingebautes Visual verwenden.

`GeneratedWeaponVariantRegistry` v2 speichert ausschliesslich sichere Paket- und
Manifestreferenzen sowie Seltenheit und erlaubten Build-Schluessel. Beim Start wird
jeder v1-Eintrag auf `power` migriert und jedes Paket erneut durch den bestehenden
`WeaponVisualAssetImporter` validiert; nur erfolgreiche Importe erhalten einen
Laufzeit-Sprite und koennen den vorgesehenen Waffenbelohnungsplatz ersetzen. Der
personalisierte `CampaignBlueprint` und `CampaignRunSnapshot` v5 tragen dieselbe
`ContentVariantId`. Dadurch setzt ein Run immer mit exakt seiner urspruenglichen
Waffenoption fort, selbst wenn spaeter weitere Varianten registriert werden.

Belohnungsknoten enthalten eine gemeinsame Liste typisierter
`CampaignRewardDefinition`-Werte. Kartenbelohnungen erzeugen Karteninstanzen,
Waffenbelohnungen erzeugen `CampaignWeaponSnapshot`-Instanzen. Die Auswahl liefert
ein `CampaignRewardResult` zurueck, waehrend der Unity-Bildschirm beide Typen ueber
dasselbe ViewModel rendert. Weitere Belohnungsarten koennen dadurch am Vertrag
ergaenzt werden, ohne einen zweiten Belohnungsbildschirm einzufuehren.

Die Archiv-Invariante verhindert halbe Zustaende: Ein Run in der Battle-Phase muss
genau ein aktives Match derselben `ContentVersion` enthalten; alle anderen Phasen
duerfen keines enthalten. So setzt `FORTSETZEN` Karte, Belohnung oder Kampf immer an
einer fachlich stabilen Grenze fort.

## Karteneffekte

Karten bestehen bevorzugt aus wiederverwendbaren, typisierten Effektbausteinen:

```text
Trigger + Condition + Target + Operation + Value + Duration + Priority
```

Neue Karten sollen meistens neue Datenkombinationen sein. Nur wirklich neue
Mechaniken erhalten einen neuen EffectHandler. Karteneffekte werden nie als
individuelle MonoBehaviours implementiert.

Im aktuellen Stand enthaelt die Pipeline die typisierten Bausteine `DirectDamage`,
`BonusDamage`, `LifeSteal`, `Healing` und `Shield`. Ein erfolgreicher, nicht
gekonterter und nicht geblockter Angriff wird an den
`CombatEffectResolver` uebergeben. `CombatResolutionOrder` ordnet jeden Effekttyp
genau einer Stufe zu. Effekte derselben Stufe bleiben in der Reihenfolge, in der sie
auf der Karte stehen. Der Resolver erzeugt fuer Karten `CardEffectApplied` sowie die
konkreten Ergebnisereignisse wie `DamageDealt`. Bei einem Konter wird die Karte
weiterhin abgelegt, ihre Effektliste aber nicht ausgefuehrt. Ein Schild ist eine
Verteidigungskarte und blockiert genau die aktuelle Angriffsaktion. Basisangriffe
verwenden dieselbe Pipeline, damit es keinen zweiten Pfad fuer Schadensregeln gibt.

Verbindliche Aufloesungsstufen:

| Nr. | Stufe | Beispiele |
| ---: | --- | --- |
| 1 | Angriffstyp aendern | Leicht wird Schwer |
| 2 | Verteidigungstyp aendern | Block wird Parade |
| 3 | Konter verhindern | Angriff kann nicht gekontert werden |
| 4 | Konter pruefen | Schere-Stein-Papier-Matrix |
| 5 | Initiative wechseln | erfolgreicher Konter |
| 6 | Ruestung brechen | Ruestungswert reduzieren |
| 7 | Schild anwenden | gesamte aktuelle Angriffsaktion blockieren |
| 8 | Direktschaden | `DirectDamage`-Baustein |
| 9 | Zusatzschaden | bedingter oder verketteter Schaden |
| 10 | Lebensraub | aus Schaden heilen |
| 11 | Reflexionsschaden | Schaden an den Angreifer zurueckgeben |
| 12 | Selbstschaden | Kosten oder Rueckstoss |
| 13 | Status | anwenden oder entfernen |
| 14 | Heilung | Lebenspunkte wiederherstellen |
| 15 | Tod pruefen | Sieger oder Gleichstand bestimmen |
| 16 | Karte ablegen | aufgedeckte Karte in den Friedhof |
| 17 | Karten ziehen | spaetere Effekte und Rundenregeln |
| 18 | Runde beenden | Abschlussereignis erzeugen |

Schild, Direktschaden, Zusatzschaden, Lebensraub, Blutung, Gift und Heilung sind
bereits aktiviert. Die uebrigen Stufen sind feste Erweiterungspunkte und noch keine
spielbaren Regeln.
Eine aufgedeckte Angriffs- oder Verteidigungskarte wird erst nach Konter-, Block- oder
Trefferaufloesung abgelegt; dadurch kann die Darstellung die Ereignisse ohne eigene
Regelausnahmen abspielen. `AttackBlocked` und `HealthRestored` machen Schild und
Heilung fuer Replay und Animation explizit sichtbar.

Schutzmassnahmen:

- maximale Effektanzahl pro Aktion
- maximale Ausloesungstiefe
- stabile Prioritaetsreihenfolge
- keine Listenmutation waehrend der Iteration
- Abbruch und Diagnose bei Effektzyklen

## Serverregeln

- Der Server ist fuer kompetitive Matches autorisierend.
- Verdeckte Plaene und Deckreihenfolgen werden nie an den Gegner gesendet.
- Jeder Spieler erhaelt eine eigene Projektion des Matchzustands.
- Befehle sind idempotent und verwenden eine Matchrevision.
- Match-Snapshot und Ereignisprotokoll werden gespeichert.
- Eine laufende Partie bleibt an ihre RulesetVersion gebunden.

Fuer den Greybox-Prototyp wird der reine C#-Regelkern lokal verwendet. Die konkrete
Backendauswahl wird nach dem Vertical Slice getroffen, damit keine fruehe
Anbieterentscheidung den Regelkern praegt.

## Teststrategie

- Unit-Tests fuer alle neun Basisvergleiche
- Szenariotests fuer Initiative und alle vier Zeiger
- Tests fuer Angriff 5 und Rundenende
- Golden Tests: Eingabezustand plus Seed ergibt feste Ereignisliste
- Invarianten: Zeiger bleiben im Wertebereich, Karten existieren nie doppelt,
  Aufloesung terminiert
- Regressionstest fuer jeden gefundenen Regelbug
- Snapshot-Roundtrip mitten in Planung, Aufloesung und nach Rundenende
- Replay-Roundtrip mit Kartenangriff, Effekten, Konter und Ereignisreihenfolge
- Unity-JSON- und Dateispeichertests inklusive ungueltiger Slot-Namen
- Unity-EditMode-Tests fuer den editierbaren Spielerplan und Touch-Zuordnungen
- Unity-EditMode- und PlayMode-Tests fuer Safe-Area-Normalisierung sowie projizierte
  Touchziel- und Schriftgroessen der Kampfsteuerung bei 1280 x 720
- Workflow-Tests fuer Moderation, Budget, Anbieterfehler, Timeout, Validierung,
  Speicherung, Revisionen und doppelte Generierungsauftraege
- spaeter automatisierte Balance-Simulationen

## Bewusst nicht vorgesehen

- kein globaler GameManager
- keine veraenderlichen globalen Singletons
- keine Spiellogik in UI-Callbacks
- keine Schadensberechnung durch Animation Events
- keine Microservices in der ersten Produktionsphase
- kein vollstaendiges Event Sourcing
- keine frei ausgefuehrten KI-Regeln oder KI-generierter Code
