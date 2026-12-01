# Projektstand

Stand: 13. November 2026

Dieses Dokument ist der zentrale Einstiegspunkt fuer neue und lange Arbeits-Chats.
Es fasst den aktuellen, bestaetigten Stand zusammen, ersetzt aber nicht die
ausfuehrlichen Fach- und Technikdokumente. Nach einer neuen verbindlichen Entscheidung
muss diese Datei zusammen mit dem betroffenen Detaildokument aktualisiert werden.

## Produktvision

`Stick Card Roguelike` ist ein mobiles, rundenbasiertes Karten-Kampfspiel im
Querformat. Beide Seiten planen gleichzeitig und verdeckt je fuenf Angriffe und fuenf
Verteidigungen. Danach wird die komplette Runde deterministisch berechnet und als
zusammenhaengende, spektakulaere 2D-Sprite-Kampfsequenz abgespielt.

Planung und nachvollziehbare Regeln sind wichtiger als Reaktionsgeschwindigkeit.
Animation, Kamera, VFX und Audio duerfen Ergebnisse darstellen, aber niemals
Kampfregeln oder Schaden berechnen.

## Verbindliche Kampfregeln

- Beide Seiten starten mit 100 Lebenspunkten.
- Der kostenlose leichte, schwere und Klassenangriff verursacht im Prototyp jeweils
  1 Schaden.
- Eine Standard-Angriffskarte verursacht 2 Schaden. Balance ist noch kein Ziel.
- Leicht wird durch Parieren, Schwer durch Blocken und der Klassenangriff durch
  Ausweichen gekontert.
- Jeder Spieler besitzt einen eigenen Angriffs- und Verteidigungszeiger. Insgesamt
  existieren vier voneinander unabhaengige Positionszeiger.
- Nach jedem Vergleich werden nur der verwendete Angriffszeiger und der verwendete
  Verteidigungszeiger weitergesetzt.
- Ein Treffer behaelt die Initiative. Ein Konter uebergibt die Initiative an den
  Verteidiger.
- Nach einem Initiativewechsel verwendet der neue Angreifer seinen eigenen aktuellen
  Angriffszeiger; der neue Verteidiger verwendet seinen eigenen aktuellen
  Verteidigungszeiger. Ein zuvor noch nicht aktiver Spieler beginnt daher bei Angriff
  1 gegen Verteidigung 1.
- Ein Konter gegen Angriff 5 verbraucht diesen Angriff und wechselt trotzdem die
  Initiative. Der Gegner darf seine verbleibende Angriffskette ausspielen. Erhaelt
  eine Seite ohne verbleibenden Angriff spaeter erneut die Initiative, endet die Runde.
- Ab Runde 2 wechselt die Startinitiative automatisch zwischen beiden Spielern. Die
  Initiative am Ende der vorherigen Runde bestimmt den naechsten Rundenstarter nicht.
- Sterben beide Figuren innerhalb derselben vollstaendig aufgeloesten Aktion, endet
  das Match unentschieden. In der Kampagne gilt das als Niederlage.

Die vollstaendige Effektreihenfolge steht in [game-design.md](game-design.md).

## Karten und Deck

- Der Prototyp verwendet einen gemeinsamen Standardkartenpool; Rain besitzt zusaetzlich
  einen geplanten Pool aus 20 charakterbezogenen Karten mit je drei Angriffsclips.
- 20 Karten pro Testdeck, fuenf Startkarten, ab Runde 2 zwei neue Karten.
- Handlimit acht; nicht ziehbare Karten bleiben in gleicher Reihenfolge oben auf dem
  Nachziehstapel.
- Bei Deckerschoepfung werden zuerst vorhandene Restkarten gezogen, dann wird der
  Friedhof deterministisch gemischt und weitergezogen.
- Karten duerfen nur in passende Angriffs- oder Verteidigungsfelder gelegt werden.
- Nur tatsaechlich aufgedeckte Karten werden verbraucht.
- Vorlaeufig kehren nicht erreichte Karten auf die Hand zurueck. Diese Regel ist noch
  nicht endgueltig bestaetigt.
- Ein Schild blockiert genau eine aktuelle Angriffsaktion inklusive aller Treffer und
  Statuseffekte. Es schuetzt nicht vor allen fuenf Angriffen.
- Kontert der normale Verteidigungstyp der Schildkarte bereits, wird der Schild nicht
  zusaetzlich ausgeloest.

## Charakter-Roadmap

- Die bisherigen Klassen-IDs `Swordsman` und `DarkMage` wurden durch stabile
  Charakter-IDs ersetzt. Alte Spielstaende werden weiterhin als Rain beziehungsweise
  Lasswell eingelesen.
- Der zentrale Katalog enthaelt 40 Figuren: Rain, Lasswell, Fina, Sakura, Nichol,
  Charlotte, Lightning, Jake, Cloud, Terra, Physalis, Zidane, Akstar, Tidus, Tifa,
  Elena, Raegen, Shantotto, Cecil, Aileen, Rikku, Balthier, Sephiroth, Noctis, Yuna,
  Aerith, Squall, Firion, Onion Knight, Kain, Rydia, Vivi, Bartz, Sora, Lunafreya,
  Sol, Lid, Ramza, Ace und Fryevia.
- Charakter, Waffenklasse und Build bleiben getrennte Achsen. Bis eigene Animationen
  authoriert sind, verwenden Figuren kontrollierte Blade- oder Magic-Fallbackprofile.
- Das Combat Animation Lab kann durch den gesamten Katalog schalten. Eigene Decks und
  Dreier-Animationsrezepte werden schrittweise pro Figur ergaenzt; Rain und Lasswell
  sind die ersten Produktionskandidaten.
- FFBE-Sprites dienen nur dem internen Prototyping und als Referenz. Eine
  Veroeffentlichung benoetigt eigene oder rechtmaessig lizenzierte Assets.

## Waffen und Builds

- Figuren sind feste, animierte 2D-Sprites mit kontrollierten Waffen- und Kontaktankern.
- Erste Waffenklassen: Einhandschwert, Grossschwert und Stab. Neue Waffenklassen
  muessen spaeter datengetrieben ergaenzbar bleiben.
- Das individuelle Waffenbild ist austauschbare Darstellung. Die Waffenklasse waehlt
  ein kontrolliertes Animationsprofil.
- Kampfwerte entstehen ausschliesslich aus validierten Effektbausteinen und
  autoritativen Katalogdaten, niemals aus einem KI-Bild oder KI-Text.
- Implementierte Builds: Kraft, Krit, Blutung, Gift und Lebensraub.
- Krit ist deterministisch und wird bei jedem dritten erfolgreichen Treffer
  ausgeloest. Blutung und Gift ticken am Rundenende.
- Karten-Waffen-Synergien verwenden validierte Tags statt konkreter Karten-IDs:
  Wucht, Praezision, Mehrschlag, Toxisch und Vampirisch.
- Seltenheit bestimmt das Build-Budget, nicht das Animationsprofil.

## Kampagne und generative KI

Generative KI ist auf zwei Aufgaben begrenzt:

1. kontrollierte Kampagnenpraesentation und Inhaltsvorschlaege,
2. Waffenbilder innerhalb validierter technischer Vorlagen.

Die KI darf keine Regeln, Schadenswerte, Effektschluessel, ausfuehrbaren Funktionen
oder frei erfundene Kartenmechaniken erzeugen. Jeder generative Ablauf besitzt
Validierung und einen spielbaren, handgeschriebenen Fallback.

Der lokale Kampagnenpfad verwendet einen austauschbaren Ollama-kompatiblen Adapter.
Der lokale Waffenpfad kann ein SDXL-Modell mit trainierter Waffen-LoRA verwenden.
Beide KI-Dienste bleiben optionale Infrastruktur; das Spiel muss ohne sie starten und
fortgesetzt werden koennen.

## Darstellung und mobile UX

- Primaere Kampfausrichtung: Smartphone-Querformat 16:9.
- Kleinste Referenz der aktuellen Greybox: 1280 x 720 mit Safe-Area-Unterstuetzung.
- In der Planungsphase haben die zehn eigenen Felder und die Aktionsauswahl Vorrang.
  Die grosse Kampfbuehne ist ausgeblendet.
- Karten und Basisaktionen liegen in horizontal scrollbaren Auswahlbereichen. Die
  zehn Felder und der Bestaetigungsbereich selbst benoetigen kein Scrollen.
- In der Aufloesung wird die Planung ausgeblendet und die Kampfbuehne sichtbar.
- Die bestaetigte Kino-Ansicht bleibt waehrend eines aktiven Beats frei von
  permanenten HUD-Elementen. Lebenspunkte, Schaden und Status erscheinen nur bei
  echten Aenderungen kurz; Pause und Tempo werden per Beruehrung eingeblendet. Die
  taktische Variante bleibt fuer Replay und Animation Lab verfuegbar.
- Die gesamte Runde wird vor der Darstellung berechnet und in eine Choreografie
  uebersetzt. Aufeinanderfolgende Treffer koennen dadurch eigene Opener-, Folgeangriff-
  und Finisher-Animationen verwenden.
- Ein Konter wird unter anderem durch ein leuchtendes beziehungsweise blitzendes Auge
  lesbar gemacht.
- Das aktuelle Combat Animation Lab kann Einzelangriffe, Konter, Combos, Bossphasen
  und Waffen-Build-Effekte ohne Aenderung des laufenden Matches abspielen.
- Die aktuellen Animationen sind ein austauschbarer Vertical Slice und werden spaeter
  noch deutlich ueberarbeitet.

## Technische Leitplanken

Das Projekt ist ein modularer Monolith mit nach innen gerichteten Abhaengigkeiten:

```text
Unity Presentation --> Application --> Domain
Unity Content ------> Game.Content --> Domain
Infrastructure ----> Application
AI Infrastructure -> Game.Generation / Game.Content
```

Verbindliche Architekturregeln:

- `Game.Domain` bleibt frei von Unity, Dateizugriff, Netzwerk und KI-Anbietern.
- UI-Callbacks melden Absichten und veraendern niemals direkt den `MatchState`.
- Die Domain berechnet die komplette Wahrheit; Presentation konsumiert nur
  ViewModels, Snapshots und bereits aufgeloeste Events.
- Keine Schadensberechnung durch Animation Events.
- Keine veraenderlichen globalen Singletons und kein globaler `GameManager`.
- Inhalt verwendet stabile IDs, validierte Kataloge und versionierte Vertraege.
- Matchsnapshot, Kampagnensnapshot und Replay sind getrennte, versionierte Formate.
- Autosaves entstehen nur an fachlich stabilen Grenzen, nicht waehrend eines
  Animationsframes.
- Neue Karten-, Waffen- und Statuseffekte werden als wiederverwendbare typisierte
  Bausteine ergaenzt, nicht als Sonderfall im zentralen Resolver.
- Lokale KI-Anbieter liegen hinter Ports und Adaptern; Anbieterwechsel duerfen Domain
  und Application nicht beruehren.

Details: [technical-architecture.md](technical-architecture.md) und
[decision-log.md](decision-log.md).

## Aktuell implementiert

- Unity-unabhaengiger C#-Regelkern und Application Layer.
- Vollstaendige Planabgabe und deterministische Rundenaufloesung mit vier Zeigern.
- Kartenhand, Nachziehstapel, Friedhof, Handlimit, Effekte und typisierte Combat Events.
- Versionierte Content-Kataloge, Matcharchive, Replays und Kampagnenarchive.
- Spielbarer Kampagnenloop mit gerichteter Karte, Verzweigungen, Kaempfen,
  Karten-/Waffenbelohnungen, Boss und Fortsetzen.
- Drei deterministische Gegnerprofile und ein zweiphasiger Dark-Mage-Boss.
- Persistentes Waffeninventar, generierte Waffenvarianten und validierte Builds.
- Lokaler Kampagnen-Worker und lokaler Waffen-Worker mit sicheren Fallbacks.
- Mobile Unity-Planung, datengetriebener 1280-x-720-Fokusmodus und automatischer
  Wechsel zur Kampfaufloesung.
- Vorausberechnete Kampfchoreografie mit Ganzkoerper-Stickfigure-Sprites, separaten
  Waffen-Sprites, gemeinsamer Kamera-Timeline, Kontakt-VFX, Kombos und eigenem
  Animationslabor.
- Hybrides Kombosystem aus modularen Bewegungsphrasen und datengetriebenen
  Signaturketten. `Leicht x5` verwendet beim Einhandschwert bereits Rush-Einstieg,
  Kreuzschnitt, Launcher, Luftfolge und Bodenabschluss mit gekoppelter Zielreaktion.
- Kontinuierliche Signaturuebergaenge halten hochgeschleuderte Ziele zwischen
  Launcher und Luftfolge in ihrer Inszenierung. Begrenzte Buehnenverschiebungen
  verhindern seitliches Herausdriften; das Animation Lab blendet seine Auswahl
  waehrend der Vorschau aus.
- Leichte Einhandschwert-Angriffe bestehen visuell aus drei schnellen,
  pose-kontinuierlichen Klingenhieben. Die Hiebzahl ist Teil des Bewegungsprofils;
  Schaden, Konter, Initiative und Positionszeiger werden weiterhin nur einmal pro
  Regelangriff ausgewertet.
- Sprite-Duellfigur: Jeder sichtbare Animationsframe ist ein vollstaendiges
  Stickfigure-Sprite ohne Bones, Glied-Transforms oder Laufzeit-Interpolation. Die
  Waffe bleibt ein separates Sprite und wird ueber Frame-Metadaten positioniert, damit
  generierte Waffenbilder austauschbar bleiben.
- Der Swordsman verwendet fuer alle Posen eine deterministisch erzeugte, klassische
  schwarze Stickfigure-Silhouette: runder Kopf, konisch zulaufender Koerper, kraeftige
  geradlinige Gliedmassen und kurze abgerundete Fuesse. Er besitzt kein farbiges Auge;
  seine austauschbare Waffe bleibt ein getrenntes Sprite. Das alte authorbare
  Swordsman-PNG-Sheet ist fuer diesen Pfad deaktiviert.
- Der Dark Mage behaelt vorerst sein authorbares 4x4-PNG-Sheet samt violettem Auge.
  Damit kann die Swordsman-Referenzfigur unabhaengig verfeinert werden, ohne den
  Sprite-Player oder die zweite Klasse umzubauen.
- Authorierbare Root-Motion-Profile takten die Bewegung beider Figuren getrennt: Der
  leichte Dreifachschlag gewinnt Raum in drei Impulsen, schwere und Klassenangriffe
  besitzen Aushol- und Beschleunigungsphasen und Konter duerfen vor dem Rueckstoss
  sichtbar vorstossen. Die Timeline behaelt weiterhin die alleinige Autoritaet ueber
  Start- und Endpositionen.
- Swordsman und Dark Mage besitzen zusaetzliche klassenspezifische Vorwaertsschritte
  mit wechselndem Fuehrungsbein. Entrance und leichter Dreifachschlag verwenden diese
  Ganzkoerper-Sprites bereits; fehlender Content faellt weiterhin auf vollstaendige
  prozedurale Ersatzframes statt auf ein Rig zurueck.
- Spriteclips besitzen jetzt positive, authorierbare Zeitgewichte pro Frame. Der leichte
  Dreifachschlag ist die erste Referenzfolge mit zwoelf steuerbaren Bildplaetzen; seine
  drei Kontaktzeitpunkte landen weiterhin gezielt auf hohem Hieb, tiefem Hieb und Stich.
  Mehrfach verwendete Posen markieren noch fehlende Zwischenzeichnungen und sind keine
  zwoelf einzigartigen Produktionsframes.
- Jeder Ganzkoerperframe kann einen eigenen Koerper-Kontaktanker tragen. Kontaktblitz
  und Trefferbetonung folgen dadurch der aktuellen Zielpose statt einer festen
  Bildschirmhoehe. Waffen-Socket und Kontaktanker bleiben unabhaengige Metadaten, damit
  die exakte Klingenspitze spaeter pro Waffe nachgezogen werden kann.
- Der schwere Angriff besitzt eine eigene datengetriebene Paarsequenz mit sieben
  synchronisierten Ganzkoerperframes: langes Ausholen, ein einzelner betonter Kontakt
  und gekoppelte hohe beziehungsweise tiefe Zielreaktion. Weitere Motion-Praefixe
  koennen dieselbe Content-Schnittstelle ohne neue Player-Sonderfaelle verwenden.
- Klassenangriffe verwenden dieselbe datengetriebene Schnittstelle mit optionaler
  Klassenauswahl. Der Swordsman besitzt eine vorwaertsgerichtete Stichfolge, waehrend
  der Dark Mage eine aufbauende Stab- beziehungsweise Zauberhaltung verwendet.
- Synchronisierte Duellreaktionen koppeln jeden visuellen Hieb eines Mehrfachangriffs
  an eine passende Bewegung des einzelnen Gegners. Die gemeinsame Timeline bleibt
  reine Praesentation und aendert den vorausberechneten Beat nicht.
- Der Boss-Phasenwechsel ist jetzt ebenfalls Teil dieser gemeinsamen rigfreien
  Duell-Timeline: Fokus, Energieausbruch und Enthuellung verwenden eine gepaarte
  Neun-Frame-Posefolge. Aura, Augenlicht, Abdunklung, Kamerazoom und Impulsblitz
  bleiben reine Praesentation; die entfesselte Aura bleibt bis zum Sequenzende sichtbar.
- Die entfesselte Bossform wird in Folgerunden als eigener Praesentationszustand an den
  Sprite-Player uebergeben. Ihre Fuenferkombo verwendet vier Signaturbewegungen:
  Abgrundsalve, Rissimpuls, Sternenlose Lanze und Weltenfinsternis. Gepaarte Posen,
  Kontakte und Root Motion sind datengetrieben; der Finisher beendet die Zielreaktion
  am Boden, ohne ein zusaetzliches Regelereignis zu erzeugen.
- Duel V2 besitzt einen unabhaengigen Ganzrunden-Compiler. Entrance, alle Exchanges und
  Settle bilden eine einzige Timeline; Positionen und Posen werden ohne Home-Reset
  weitergereicht. Leichte Angriffe enthalten drei Kontaktmarker, von denen nur der
  letzte das bereits entschiedene Regelergebnis praesentiert. Konter hinterlassen den
  neuen Angreifer in einer direkten Anschlussposition.
- Der Sprite-Duellpfad laeuft im Animation Lab und in der regulaeren Kampfaufloesung:
  zwei Ganzkoerper-Spritefiguren, eine orthografische Kamera, gemeinsame Zeitbasis, feste
  Waffen-Sockets, drei synchronisierte Kontakte pro leichtem Angriff sowie
  Kontaktblitz und Kamerakick. Die Duellbuehne deckt waehrend der Wiedergabe den
  gesamten Kampfbereich ab, damit keine alte Kampfoberflaeche sichtbar bleibt.
- BonusDamage, Critical, Schild, Heilung, Lebensraub, Blutung und Gift besitzen jetzt
  eigene gepoolte Welt-Effekte im aktiven Sprite-Duellpfad. Sie lesen ausschliesslich
  unveraenderliche Effekt-Cues. Ein zeitbasierter Nachlauf bleibt ueber Cue-Grenzen und
  am Sequenzende sichtbar, ohne die Kampfregeln oder das Replay-Ergebnis zu veraendern.
- Der bestehende RectTransform-/Rig-Player wird von der aktiven Kampfaufloesung nicht
  mehr verwendet und bleibt nur bis zur abschliessenden Bereinigung als Legacy-Code
  erhalten. Die feste 2D-Duellbuehne zeigt genau zwei Figuren; Gegner kommen nicht
  seitlich in die Szene nach.
- HUD-armer Kinomodus: normale Kampf-Beats blenden Lebensleisten, Vergleichstexte,
  Comboanzeigen und Status-Badges aus; Werte erscheinen nur bei echten Aenderungen
  sowie kurz bei Sequenzstart und Rundenende.
- Beruehrungsbasiertes Kampf-Overlay: Pause und die konfigurierbaren Tempostufen
  0,5x, 1x und 1,5x erscheinen nur auf Wunsch; es schliesst automatisch und haelt
  ausschliesslich Animation sowie Kampf-Audio an.
- Automatisierte 1280-x-720-Abnahme fuer Kampfsteuerung: Safe-Area-Einbindung,
  mindestens 48 Bildschirm-Pixel hohe Touchziele und mindestens 14 Bildschirm-Pixel
  grosse Beschriftung sind als Layoutvertrag getestet.
- Datengetriebene Audio- und Layoutprofile, damit Darstellung ohne Regelcode
  angepasst werden kann.

Die ausfuehrliche Featureliste steht in der [README](../README.md).

Der erste charakterbezogene Kartenentwurf ist im
[Rain-Kartenpool v0.1](rain-card-pool-v0.1.md) festgehalten. Er verbindet 20
Regelkarten mit validierten Animationsrezepten aus den zusammengefuehrten
Rain-Formen. Das Deck ist das aktive Startdeck fuer freie Kaempfe und neue
Kampagnenlaeufe. Jede Karte besitzt exakt drei vorhandene Quellclips. Dreifachschnitt
und Feuerklinge sind visuell bestaetigt; die restlichen 18 Rezepte besitzen
ausgewaehlte Quellen, benoetigen aber noch Frame-, Kontakt- und Root-Motion-Abnahme.
Beim Ausspielen wird die stabile Karten-ID jetzt durch Regelereignis, Replay,
Choreografie und Duel-V2-Timeline getragen. Der Sprite Player waehlt damit automatisch
das zu dieser Karte gehoerende Dreier-Rezept. Fuer `PreviewApproved`-Rezepte spielt
der mobile Duel-V2-Pfad die vorab gepackten Originalframes samt relativer Framezeiten
direkt ab. `SourceSelected`-Rezepte bleiben bis zur visuellen Abnahme auf dem
Ganzkoerper-Fallback.

## Verifizierter Qualitaetsstand

Letzte gezielte Unity-Pruefung am 13. November 2026:

- Ein neuer Sprite- und Animations-Browser ist ueber `SPRITES` im Kampfbildschirm
  erreichbar. Er katalogisiert 3.087 FFBE-Referenzfiguren mit 37.968 Animationen.
- Suche nach Name, Serie oder ID, Seitenwechsel, Animationsauswahl, Pause und vier
  Tempostufen wurden im laufenden Unity-Spiel geprueft.
- Sprite-Eintraege mit einem eindeutigen gemeinsamen Basisnamen und derselben Serie
  werden als eine datengetriebene Figurenklasse angezeigt. Ihre Formnamen,
  Varianten-ID und Quell-ID bleiben nachvollziehbar, waehrend alle Animationen in
  einem gemeinsamen Pool liegen. Bestaetigte Crossover-Kostueme werden ueber eine
  kleine, explizite Zuordnung ihrer Hauptfigur zugewiesen.
- Die Familienzusammenfuehrung wurde mit `Rain (34)` verifiziert: 12 benannte Formen,
  darunter Dark Rain, Aldore King Rain und Hunter Rain, liefern gemeinsam 425
  Animationen. Kombinationsfiguren wie `Rain & Fina` bleiben getrennt.
- Gleich klingende, aber eigenstaendige Figuren aus verschiedenen Reihen bleiben
  getrennt, etwa `Adam`/`Adam Jensen`, `Edward`/`Edward Elric`, `Roy`/`Roy Mustang`
  und `Cloud`/`Cloud of Darkness`. Bestaetigte Varianten wie `Hunter Rain`,
  `Cloud (KH)` und `Sephiroth (KH)` werden dagegen gezielt zusammengefuehrt.
- Idle und normaler Angriff von Hess King Lasswell wurden direkt aus dem Archiv
  vorbereitet, lokal zwischengespeichert und mit den originalen Framezeiten abgespielt.
- Die Referenzdaten werden nur bei Auswahl aus dem externen Archiv dekodiert; Unity
  importiert nicht zehntausende Einzelbilder. Das ist ein Desktop-Entwicklungswerkzeug,
  kein mobiler Laufzeitpfad.
- FFBE-Grafiken dienen ausschliesslich der internen Prototyp- und Animationsanalyse.
  Fuer eine Veroeffentlichung werden eigene oder rechtmaessig lizenzierte Figuren benoetigt.

- .NET-Regeln, Anwendung, Content und Generierung: 174 von 174 Tests bestanden.
- EditMode: 239 von 239 Tests bestanden.
- PlayMode: 27 von 27 Tests bestanden.
- Zusaetzlich wurde der Swordsman im Combat Animation Lab in Kampfhaltung und leichtem
  Angriff visuell geprueft; die kuerzeren Fuesse bleiben in beiden Posen kompakt und die
  schwarze Silhouette bleibt vor dem Buehnenlicht lesbar.
- Der PlayMode-Test deckt unter anderem Safe Area, zehn Planungsfelder,
  Aktionsbereiche, Ganzkoerper-Spritebuehne, Waffen-Loadouts, den Wechsel von
  Planung zu Aufloesung und den sichtbaren Boss-Phasenwechsel ab.

Der regulaere Gesamtcheck wird im Projektordner mit folgendem Skript gestartet:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

Neue Funktionen benoetigen Tests auf der niedrigsten sinnvollen Schicht. Jeder
gefundene Regelbug erhaelt vor oder zusammen mit der Korrektur einen Regressionstest.

## Bewusste Prototypgrenzen

- Spielbalance, Siegquoten und finale Matchdauer sind noch nicht bewertet.
- Die 40 Charaktere muessen im ersten Regeltest noch nicht unterschiedlich stark sein;
  eigene Decks und Animationen werden schrittweise authoriert.
- Grafik, Animationen, Audio und UI sind noch keine Produktionsqualitaet.
- Der konkrete spaetere Multiplayer-Backendanbieter ist nicht festgelegt.
- Portrait ist nicht die Referenz fuer den Kampfbildschirm.
- KI ist kein notwendiger Laufzeitpfad und keine Autoritaet fuer Spielmechanik.

## Offene Entscheidungen und naechste Schritte

Naechster empfohlener Arbeitsschritt:

1. Rain und Lasswell werden im laufenden Duell gleichzeitig als echte Sprite-Figuren
   dargestellt. Beide verwenden denselben Figurenmassstab und werden anhand der
   nativen FFBE-Blickrichtung automatisch zum Gegner gespiegelt. Eine datengetriebene
   Kontaktbewegung schliesst beim Treffer die Distanz, haelt Mehrfachkombos in
   Reichweite und bewahrt die kontinuierlichen Endpositionen. Kartenrezepte koennen
   eigene Trefferzeitpunkte und Kontaktabstaende definieren. Rains Dreifachschnitt
   verwendet jetzt drei echte `3atk`-Clips mit drei authorierten Kontakten und wurde
   in Zeitlupe visuell bestaetigt. Als Naechstes Bodenlinie, Gesamttempo und Root
   Motion pro Animation visuell feinabstimmen.
2. Rains 18 noch nicht bestaetigte Rezepte einzeln pruefen und erst danach auf
   `PreviewApproved` setzen sowie in den mobilen Atlasexport aufnehmen.
3. Danach dasselbe Verfahren auf Lasswell und die Figuren mit den groessten
   kuratierten Animationspools uebertragen.
4. Pro Charakter Idle, Bewegung, Angriff, Treffer, Verteidigung und Sieg als
   Produktions-Mindestumfang festlegen.
5. Den datengetriebenen Sprite-Pfad nach Rain und Lasswell auf Fina, Sakura, Sol
   und danach den restlichen Kader erweitern. Stickfigure- und Rig-Fallbacks duerfen
   nicht mehr als sichtbare Kampffiguren verwendet werden.

Weitere offene Punkte:

- Regel fuer nicht erreichte Karten endgueltig bestaetigen.
- Mindestens 30 Papier- oder automatisierte Testpartien dokumentieren.
- Mulligan, erlaubte Kartenkopien, Planungstimer und spaetere Wirkung falscher
  Verteidigungen entscheiden.
- Zielgeraete und minimale Leistung festlegen.
- Moderations- und Kostenlimits fuer optionale Generierungsdienste festlegen.
- Unity- und Paketversionen fuer einen reproduzierbaren Release fixieren.

Der operative Aufgabenstand bleibt im
[preproduction-backlog.md](preproduction-backlog.md); Entscheidungen werden mit
Begruendung im [decision-log.md](decision-log.md) festgehalten.

## Dokumentenlandkarte

- [AGENTS.md](../AGENTS.md): gemeinsame Arbeitsregeln fuer Projekt-Agents
- [Subagents.md](../Subagents.md): Rollen, Dateizustaendigkeiten und koordinierte Uebergaben
- [game-design.md](game-design.md): vollstaendige Spielregeln und Effektreihenfolge
- [technical-architecture.md](technical-architecture.md): Schichten, Datenvertraege,
  Speichern, Replay und Teststrategie
- [decision-log.md](decision-log.md): bestaetigte Entscheidungen mit Begruendung
- [content-catalog.md](content-catalog.md): Karten, Decks, Encounter und Content-Versionen
- [generative-content.md](generative-content.md): sichere KI-Grenzen und lokale Worker
- [mobile-planning-wireframe.md](mobile-planning-wireframe.md): mobile Planungs-UX
- [mobile-resolution-wireframe.md](mobile-resolution-wireframe.md): kontinuierliche
  Kampfaufloesung und HUD-Hierarchie
- [combat-animation-timing.md](combat-animation-timing.md): Phasen, Pacing-Ziele und
  Referenzzeiten
- [paper-prototype-v0.1.md](paper-prototype-v0.1.md): von Hand spielbare Testfassung
- [preproduction-backlog.md](preproduction-backlog.md): offene und abgeschlossene Aufgaben

## Uebergaberegel fuer kuenftige Chats

Ein neuer Arbeits-Chat soll zuerst dieses Dokument und danach nur die fuer die Aufgabe
relevanten Detaildokumente lesen. Bestaetigte Regeln werden nicht stillschweigend
geaendert. Nach einer abgeschlossenen, projektpraegenden Aenderung sind mindestens
dieses Dokument, das Entscheidungsprotokoll beziehungsweise der Backlog und die
betroffenen Tests gemeinsam zu aktualisieren.
