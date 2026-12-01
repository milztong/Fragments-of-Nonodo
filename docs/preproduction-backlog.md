# Vorproduktions-Backlog

## Technischer Zwischenstand

- [x] Unity-unabhaengigen Regelkern anlegen
- [x] vier Positionszeiger und Initiative implementieren
- [x] Angriffsfeld-5-Regel implementieren
- [x] Standardkarten, Hand, Nachzieh- und Ablagestapel implementieren
- [x] Planabgabe beider Spieler implementieren
- [x] erste und folgende Ziehphase implementieren
- [x] automatisierte Domain-Tests im Debug- und Release-Build ausfuehren
- [x] Application Layer fuer komplette Rundenablaeufe implementieren
- [x] typisierte Karteneffekt-Pipeline v1 mit direktem Schaden implementieren
- [x] versionierten, datengetriebenen Karten- und Deckkatalog implementieren
- [x] Katalogschema und Startvalidierung implementieren
- [x] jedes Match unveraenderlich an seine Content-Version binden
- [x] lokalen Greybox-Client anbinden
- [x] ersten spielbaren Kampagnenloop mit Karte, Kampf und Belohnung anbinden
- [x] Kampagnen- und Matchzustand gemeinsam versioniert speichern
- [x] datengetriebene Encounter-Definitionen und drei Gegnerprofile anbinden
- [x] lebenspunktgesteuerte Encounter-Phasen und sichtbaren Bossphasenwechsel anbinden
- [x] Bossphasenwechsel auf der Kampfbuehne mit Kamera, Aura, Augenlicht und Audio inszenieren
- [x] entfesselte Bossform ueber Folgerunden hinweg darstellen und mit eigenen Signaturangriffen ausstatten

## Meilenstein 1: Regelpaket

- [x] Regel fuer Konter gegen Angriff 5 festlegen
- [x] Lebenspunkte und Basisschaden fuer v0.1 definieren
- [x] Startinitiative nach Runde 1 als automatischen Spielerwechsel definieren
- [ ] Regeln fuer nicht erreichte Karten festlegen
- [x] Deckerschoepfung als deterministisches Mischen des Friedhofs festlegen
- [x] Handlimit von acht Karten ohne automatisches Abwerfen implementieren
- [x] Gleichzeitigen Tod als Unentschieden und Kampagnenniederlage festlegen
- [x] Effektreihenfolge als verbindliche Tabelle definieren
- [x] Papierkartensatz v0.1 fuer zwei Klassen definieren
- [ ] mindestens 30 Testpartien dokumentieren

Abnahmekriterium: Eine unbeteiligte Person kann eine Partie nur anhand des
Regelwerks korrekt leiten.

## Meilenstein 2: UX und Art-Richtung

- [x] durchsuchbaren In-Game-Browser fuer 3.087 FFBE-Referenzfiguren und ihre 37.968 Animationen anbinden
- [x] Animationsframes nur bei Auswahl dekodieren und im lokalen Vorschau-Cache speichern
- [x] Sprite-Formen serienbewusst und mit kuratierten Crossover-Zuordnungen zu Figurenklassen mit gemeinsamem Animationspool zusammenfassen
- [ ] zwei Referenzfiguren fuer Swordsman und Dark Mage anhand des Browsers verbindlich auswaehlen
- [ ] rechtlich unabhaengige Produktionssprites aus den ausgewaehlten Bewegungsreferenzen ableiten
- [x] Querformat als primaere Kampfausrichtung bestaetigen
- [x] Wireframe fuer Planungsphase erstellen
- [x] Wireframe fuer Kampfaufloesung erstellen
- [x] Lesbarkeit von zehn Feldern auf kleinen Smartphones pruefen
- [x] Stickfigure-Silhouette und Ganzkoerper-Spriteformat definieren
- [x] klassische, anatomisch nicht ausgeformte Stickfigure als finalen Figurenstil bestaetigen
- [x] Swordsman-Basissilhouette mit schwarzem Rundkopf, konischem Koerper und kurzen abgerundeten Fuessen umsetzen
- [x] WeaponSocket und Waffenbegrenzungen definieren
- [x] drei Waffenklassen visuell unterscheiden
- [x] Animations-Timing fuer leichte und schwere Angriffe festlegen
- [x] HUD-armen Kinomodus mit beruehrungsbasiertem Pause- und Tempo-Overlay umsetzen
- [x] erste isolierte Duel-V2-Weltbuehne mit zwei Figuren und orthografischer Kamera umsetzen
- [x] leichten Dreifachschlag als synchronisierte Zwei-Figuren-Sequenz sichtbar abspielen
- [x] Animationslabor und Hauptkampf auf denselben rigfreien Sprite-Player umstellen
- [x] datengetriebene Root-Motion-Profile fuer Dreifachschlag, Schwer, Klasse, Konter und Block umsetzen
- [x] schweren Angriff als eigene synchronisierte Angreifer-Ziel-Posefolge authorieren
- [x] Klassenangriff mit getrennten Posefolgen fuer Swordsman und Dark Mage authorieren
- [x] Boss-Phasenwechsel als rigfreie gepaarte Sprite-Sequenz mit Aura, Augenlicht und Kamera authorieren
- [x] Phase-2-Bosskombo mit vier Signaturbewegungen und dauerhaftem entfesseltem Look authorieren
- [x] Karten- und Statuseffekte auf gepoolte Welt-Effekte des Sprite-Duells migrieren
- [x] erste wechselnde Lead-/Rear-Schrittfolgen fuer Entrance und leichten Angriff als Ganzkoerper-Sprites authorieren
- [x] variable Frame-Zeitgewichte und zwoelfteilige Referenzfolge fuer den leichten Dreifachschlag umsetzen
- [ ] wiederholte Posen der leichten Referenzfolge durch einzigartige Zwischenframes fuer beide Figuren ersetzen
- [ ] Schrittfolgen auf Schwer, Klasse, Konter-Rueckwege und weitere Waffenfamilien ausweiten
- [ ] Waffen-Griffpunkte und Trefferabstaende pro Frame visuell verfeinern
- [ ] nicht mehr aktiven Legacy-Rig-Player und seine Rig-Tests entfernen

Abnahmekriterium: Planung und Reihenfolge sind ohne Erklaerung erkennbar.

## Meilenstein 3: Inhaltsdefinition

- [x] Swordsman und Dark Mage als erste Klassen festlegen
- [x] erweiterte Klassen-Roadmap mit Blade Dancer, Lancer, Soul Reaper, Martial Master, Gladiator und Summoner festlegen
- [x] Klassenidentitaet von Waffenklasse und frei kombinierbaren Builds trennen
- [ ] Swordsman-Referenzsequenz fertigstellen, bevor eine dritte Klasse produziert wird
- [ ] Ultimate-Regeln fuer Aufladung, Slotverbrauch, Konter und Replay entscheiden
- [x] mechanisch identische Standard-Testdecks definieren
- [x] erste Effektbausteine fuer Karten v0.2 implementieren
- [x] drei Gegner-Archetypen definieren
- [x] einen Boss mit zwei Phasen definieren
- [x] erste VFX-Themen fuer Klinge, Magie, Schild, Heilung, Lebensraub und Bonusschaden definieren
- [x] Kampagnenknoten und Belohnungsbudgets definieren

Abnahmekriterium: Der geplante Vertical Slice benoetigt keine unbekannte
Kernmechanik mehr.

## Meilenstein 4: Generative Inhaltsgrenzen

- [x] Schema fuer CampaignBlueprint festlegen
- [x] anbieterunabhaengigen Kampagnen-Workflow mit Reparatur und Fallback implementieren
- [x] lokalen Kampagnen-HTTP-Worker und austauschbaren Open-Weight-Modelladapter implementieren
- [x] eindeutige thematische Kampagnennamen per Prompt und Compilergrenze absichern
- [ ] Schema fuer CharacterVisualSpec festlegen
- [x] Schema fuer WeaponGenerationRequest festlegen
- [x] Schema fuer generierte WeaponVisualAssets festlegen
- [x] automatische Waffenpruefungen definieren
- [x] Standardwaffen als Fehlerpfad festlegen
- [x] Ersatztexte fuer generierte Kampagneninhalte festlegen
- [ ] Moderations- und Kostenlimits festlegen
- [x] serverseitigen Waffen-Workflow und Speicherung generierter Inhalte planen

Abnahmekriterium: Jeder KI-Ausfall besitzt einen funktionsfaehigen Ersatzpfad.

## Meilenstein 5: Freigabe fuer Greybox

- [ ] Kernregeln nach Testdaten ueberarbeiten
- [ ] offene Blocker im Entscheidungsprotokoll schliessen
- [ ] Zielgeraete und minimale Leistung festlegen
- [ ] Unity-Version und Paketversionen fixieren
- [ ] Repository- und Assembly-Struktur freigeben
- [ ] Teststrategie und Definition of Done bestaetigen

Abnahmekriterium: Erst jetzt beginnt die Implementierung.
