# Entscheidungsprotokoll

Dieses Dokument verhindert, dass spaetere Aenderungen ohne Kontext erfolgen.

## Bestaetigt

### D-001: Vier unabhaengige Positionszeiger

Status: Bestaetigt

Jeder Spieler besitzt einen eigenen Angriffs- und Verteidigungszeiger. Nach einem
Vergleich bewegen sich nur der Angriffszeiger des Angreifers und der
Verteidigungszeiger des Verteidigers. Ein Konter wechselt die Initiative, uebernimmt
aber keinen Positionsstand der anderen Richtung.

### D-002: Stickfigure statt generierter Vollfigur

Status: Praezisiert durch D-081

Die Kampffigur bleibt eine vorbereitete Stickfigure. Die konkrete technische Form
wurde spaeter in D-081 von einem Rig auf vollstaendige Spriteframes umgestellt.

### D-003: KI-generierte Waffenvisualisierung

Status: Bestaetigt

Die KI darf Waffenbilder innerhalb technischer Vorlagen generieren. Spielwerte und
Waffenklasse stammen aus validierten Definitionen.

### D-004: KI fuer Roguelike-Kampagnen

Status: Bestaetigt

Generative KI erstellt narrative Ausgestaltung und kontrollierte Inhaltsvorschlaege.
Kampagnenstruktur, Schwierigkeit, Belohnungen und Kampfregeln bleiben regelbasiert.

### D-005: Noch keine Implementierung

Status: Abgeloest am 13.10.2026

Das Projekt beginnt mit Regelwerk, Papierprototyp, UX-Planung und technischen
Vertraegen. Nach Festlegung der ersten Testregeln wurde der isolierte Regelkern auf
ausdruecklichen Wunsch begonnen. Ein Unity-Client wird weiterhin erst spaeter
angelegt.

### D-006: Konter gegen Angriff 5

Status: Bestaetigt

Angriff 5 wird als verwendet markiert. Ein erfolgreicher Konter wechselt trotzdem
die Initiative und der Gegner darf seine verbleibende Angriffskette fortsetzen.
Erhaelt ein Spieler ohne verbleibenden Angriff spaeter erneut die Initiative, endet
die Runde.

### D-007: Testwerte v0.1

Status: Bestaetigt

Beide Seiten starten mit 100 Lebenspunkten. Kostenlose Basisattacken verursachen
1 Schaden. Standard-Angriffskarten verursachen 2 Schaden und besitzen genau einen
Angriffstyp. Balance ist noch kein Testziel.

### D-008: Erste Klassen

Status: Bestaetigt

Der Papierprototyp verwendet ausschliesslich Swordsman und Dark Mage. Beide sind in
v0.1 mechanisch identisch, damit die Kernregeln isoliert getestet werden koennen.

### D-009: Implementierung beginnt im Regelkern

Status: Bestaetigt

Die erste Implementierung ist eine Unity-unabhaengige `netstandard2.1`-Bibliothek.
Planung, Kartenverwaltung und Kampfaufloesung werden automatisiert getestet, bevor
Benutzeroberflaeche und Animationen angeschlossen werden.

### D-010: Karten besitzen typisierte Effektlisten

Status: Bestaetigt

Eine Karte speichert ihre Wirkung als unveraenderliche Liste typisierter
Effektdefinitionen. Treffer, Konter und Initiative bleiben im Regelkern. Die
Effektaufloesung laeuft erst nach einem erfolgreichen Vergleich und erzeugt eigene
Domain Events. Unity zeigt diese Ereignisse nur an und fuehrt keine Kartenregeln aus.

### D-011: Inhaltsdaten liegen hinter einem validierten Katalog

Status: Bestaetigt

Karten und Decklisten werden ueber stabile IDs und eine explizite Content-Version
beschrieben. `Game.Content` ist unabhaengig von Unity und vom Dateiformat. Der aktuelle
Unity-Adapter liest JSON, akzeptiert nur bekannte typisierte Werte und erstellt den
Katalog atomar vor Matchbeginn. Neue Karten aus vorhandenen Effektbausteinen benoetigen
keine Aenderung an Kampf- oder Darstellungscode.

### D-012: Content-Version ist Teil des Matchzustands

Status: Bestaetigt

Jedes Match erhaelt bei seiner Erstellung die `ContentVersion` des validierten
Katalogs. Der Wert ist unveraenderlich und verwendet ordinale Gleichheit. Spaetere
Speicherstaende, Replays und Servermatches muessen diese Version vor dem Fortsetzen
gegen den verfuegbaren Katalog pruefen; ein stiller Wechsel der Kartendaten ist nicht
zulaessig.

### D-013: Speicherzustand und Replay sind getrennte, versionierte Vertraege

Status: Bestaetigt

`MatchSnapshot` speichert den fortsetzbaren Zustand ausschliesslich mit stabilen IDs
und wird beim Laden gegen den Content-Katalog validiert. Der geordnete Ereignisstrom
wird separat aufgezeichnet und dient der Darstellung sowie Replays; er rekonstruiert
keinen Matchzustand. Beide Teile werden gemeinsam in einem versionierten
`MatchArchive` transportiert. Unity serialisiert nur ueber einen Adapter am Rand des
Systems, sodass weder JSON noch Dateizugriffe in Domain oder Application gelangen.

### D-014: Autosave folgt Matchgrenzen, nicht Animationsframes

Status: Bestaetigt

Automatisch gespeichert wird nur ein gueltiger Domain-Zustand: bei Matcherstellung,
nach der vollstaendigen Rundenaufloesung, nach dem Wechsel in die naechste Runde und
beim Pausieren oder Beenden. Animationen laufen ausschliesslich aus dem bereits
erzeugten Replay-Verlauf und besitzen keinen eigenen Speicherzustand. Ein vorhandener
Continue-Slot darf beim Start nicht durch das neue Vorschaumatch ersetzt werden.
Planungseingaben bleiben gesperrt, bis der Spieler `FORTSETZEN` oder den bewussten
Neustart gewaehlt hat.
Teilweise ausgefuellte Planfelder bleiben bis zur Bestaetigung ein UI-Entwurf; ihre
Persistierung benoetigt spaeter einen eigenen versionierten Draft-Vertrag.

### D-015: Kampagnenentwurf und laufender Run sind getrennt

Status: Bestaetigt

`CampaignBlueprint` ist unveraenderlicher, versionierter Content und beschreibt nur
Knoten, Verbindungen, Begegnungsreferenzen und moegliche Belohnungen. `CampaignRun`
enthaelt ausschliesslich den veraenderlichen Fortschritt: Phase, aktuellen Knoten,
abgeschlossene und freigeschaltete Knoten sowie konkrete Karteninstanzen. Damit kann
ein handgeschriebener, regelbasierter oder KI-unterstuetzter Generator denselben
validierten Blueprint liefern, ohne direkten Zugriff auf den Laufzustand zu erhalten.

### D-016: Ein Kampagnenarchiv besitzt hoechstens ein aktives Match

Status: Bestaetigt

Der Continue-Slot speichert den versionierten `CampaignRunSnapshot` und nur waehrend
der Battle-Phase zusaetzlich genau ein `MatchArchive`. Beide muessen dieselbe
`ContentVersion` besitzen. Karten-, Reward-, Abschluss- und Niederlagenphasen duerfen
kein aktives Match enthalten. Der Battle-Controller meldet Archive an den aeusseren
Kampagnenkoordinator, kennt aber weder Kampagnenknoten noch Dateipfade. Dadurch bleibt
das Kampfsystem einzeln testbar und der Run kann nach einem App-Neustart konsistent
an der Karte, in der Belohnungsauswahl oder im Kampf fortgesetzt werden.

### D-017: Gegnerplanung erhaelt keine verdeckten Spielerinformationen

Status: Bestaetigt

Eine Gegnerstrategie bekommt ausschliesslich ihre Rundennummer und Angriffe, die in
bereits abgeschlossenen Runden tatsaechlich im Replay aufgedeckt wurden. Der aktuelle
Spielerplan, nicht gezogene Karten und verdeckte Felder sind nicht Teil ihres
Eingabevertrags. Encounter-Daten waehlen nur einen typisierten Planstil; die
Strategien bleiben deterministisch und erzeugen ausschliesslich regulaere
`PlayerPlanSubmission`-Werte. Damit gelten fuer KI und Spieler dieselben Kampfregeln,
und ein Match bleibt reproduzierbar.

### D-018: Bossphasen werden aus Lebenspunkten abgeleitet

Status: Bestaetigt

Eine Encounter-Phase ist unveraenderlicher Content mit stabiler ID, Anzeigename,
Lebenspunktschwelle und typisiertem Gegnerprofil. Die aktive Phase wird aus den
aktuellen gegnerischen Lebenspunkten berechnet und nicht zusaetzlich im Spielstand
gespeichert. Ein Wechsel erfolgt erst nach Abschluss der laufenden Kampfsequenz, wird
dann sichtbar angekuendigt und beeinflusst die Gegnerplanung ab der folgenden Runde.
Damit bleiben Replays fluessig, Speicherstaende widerspruchsfrei und spaetere Bosse um
weitere datengetriebene Phasen erweiterbar.

Die visuelle Transformation ist ein optionaler Teil der bereits vorausberechneten
Praesentationssequenz. Sie laeuft nach dem letzten Kampf-Beat, aber vor dem Ausblenden
der Kampfbuehne. Ein separates, unveraenderliches Praesentationsprofil steuert Farbe,
Timing, Kamera und Pulszahl; es darf weder Lebenspunkte noch Initiative oder Plaene
veraendern.

Auch die dauerhafte Darstellung der aktiven Bossphase wird aus derselben abgeleiteten
Phase konfiguriert und nicht gespeichert. Phase-spezifische Bewegungsprofile sind reine
Praesentationsdaten: Sie duerfen Namen, Timing, Reichweite und Trefferwirkung der
Animation bestimmen, aber keine bereits entschiedenen Kampfergebnisse veraendern.

### D-019: Die Startinitiative wechselt in jeder Runde

Status: Bestaetigt

Ab Runde 2 startet immer der andere Spieler als in der unmittelbar vorherigen Runde.
Die am Rundenende aktive Initiative ist davon unabhaengig. `MatchState` speichert den
unveraenderten Rundenstarter getrennt vom aktuellen Angreifer und berechnet den
naechsten Starter selbst. Dadurch koennen UI, Gegnerlogik und Application Layer die
Regel nicht unterschiedlich auslegen. Das Snapshot-Format wurde fuer dieses neue
Pflichtfeld auf Version 2 angehoben; inkompatible Prototyp-Spielstaende werden beim
Start als veraltet erkannt.

### D-020: Der Friedhof wird bei Deckerschoepfung neu gemischt

Status: Bestaetigt

Reicht der Nachziehstapel fuer einen Kartenzug nicht aus, werden zuerst alle dort noch
liegenden Karten gezogen. Anschliessend wird der gesamte Friedhof per Fisher-Yates
gemischt, als neuer Nachziehstapel eingesetzt und der begonnene Zug fortgesetzt. Sind
beide Stapel leer, endet nur der Kartenzug; es gibt keinen Erschoepfungsschaden.

Das Mischen verwendet einen eigenen deterministischen Zustand im `PlayerDeckState`.
Dieser Zustand wird im Snapshot gespeichert, damit Laden, Replays und automatisierte
Tests dieselbe Reihenfolge erhalten. Wegen dieses neuen Pflichtfelds verwendet
`MatchSnapshot` Formatversion 3; aeltere Prototyp-Spielstaende werden als inkompatibel
erkannt.

### D-021: Das Handlimit stoppt den Kartenzug

Status: Bestaetigt

Eine Hand enthaelt maximal acht Karten. Ein Kartenzug fuellt nur freie Handplaetze;
darueber hinaus angeforderte Karten bleiben in unveraenderter Reihenfolge oben auf dem
Nachziehstapel. Es findet weder automatisches Abwerfen noch Vernichten statt. Die
Deckmischung wird nur ausgeloest, wenn tatsaechlich mindestens eine Karte gezogen
werden kann und der Nachziehstapel dafuer leer ist.

Snapshots mit mehr als acht Handkarten verletzen die Domain-Invariante. Das
`MatchSnapshot`-Format wurde deshalb auf Version 4 angehoben; inkompatible
Prototyp-Spielstaende werden am Start erkannt.

### D-022: Die Kampfaufloesung besitzt eine feste Stufenfolge

Status: Bestaetigt

Kampf- und Karteneffekte werden ueber eine zentrale, im Regelkern definierte
Stufenfolge aufgeloest. Sie beginnt mit Typaenderungen und Konterpruefung, fuehrt dann
Schutz, Schaden, Heilung und Status aus und endet mit Todespruefung, Kartenablage,
Kartenzug und Rundenende. Effekte derselben Stufe behalten ihre Reihenfolge auf der
Karte. Neue Effekttypen muessen ihrer Stufe explizit zugeordnet werden; ein unbekannter
Typ darf nicht still ausgefuehrt werden.

Der Prototyp aktiviert vorerst nur `DirectDamage`. Alle weiteren Stufen sind stabile
Erweiterungspunkte. Eine aufgedeckte Karte gelangt erst nach der Konter- oder
Trefferaufloesung in den Friedhof. Das Snapshot-Format bleibt Version 4, da sich kein
gespeicherter Vertrag geaendert hat.

### D-023: Das erste Spezialeffektpaket enthaelt einen Einmal-Schild

Status: Bestaetigt

`BonusDamage`, `LifeSteal`, `Healing` und `Shield` ergaenzen `DirectDamage` als erste
spielbare Effektbausteine. Heilung ist auf 100 LP begrenzt; Lebensraub verwendet nur
den tatsaechlich verursachten Schaden. Eine Schildkarte liegt in genau einem
Verteidigungsfeld. Ihr Verteidigungstyp nimmt zuerst an der normalen Konterpruefung
teil. Bei einem Konter wird der Schild nicht ausgeloest. Andernfalls blockiert er die
gesamte aktuelle Angriffsaktion, wird abgelegt und aendert die Initiative nicht.

Karten besitzen nun einen festen Einsatzbereich `Attack` oder `Defense`. Dadurch
aendert sich der gespeicherte Planvertrag; `MatchSnapshot` verwendet Formatversion 5.
Der Inhaltskatalog verwendet `prototype-0.4`. Gleichzeitiger Tod in einer vollstaendig
aufgeloesten Aktion ist ein Unentschieden und gilt in der Roguelike-Kampagne als
Niederlage.

### D-024: Karten-VFX werden ausschliesslich aus Domain Events abgeleitet

Status: Bestaetigt

`CombatEffectCueFactory` uebersetzt bereits entschiedene Ereignisse in visuelle Hinweise
fuer Bonusschaden, Heilung, Lebensraub und Schild. `CombatEffectVfxDirector` spielt diese
Hinweise aus festen Objekt-Pools ab. Die Darstellung berechnet weder Schaden noch Heilung
neu; auch die Lebenspunkte-HUD verwendet nur die Endwerte aus `DamageDealt` und
`HealthRestored`. Die vier Effekte besitzen echte Match-Szenarien im Animation Lab.
Ein Schildblock verwendet eine eigene Abwehrreaktion und wird nicht als Treffer gezeigt.

### D-025: Waffenvisuals besitzen einen validierten Vertrag am WeaponSocket

Status: Bestaetigt

`WeaponVisualSpec` trennt das Aussehen einer Waffe von Klasse, Karten und Kampfwerten.
Der Vertrag enthaelt Visual-ID, Waffenklassen-ID, sichtbare Groesse, Griffpunkt, Farben, Trail
und optional ein Sprite. `WeaponVisualRenderer` rendert Einhandschwert, Grossschwert
oder Stab ueber wiederverwendbare UI-Objekte auf demselben WeaponSocket. Generierte
Sprites muessen Hochformat, 32 bis 2048 Pixel gross und innerhalb der festgelegten
Rig-Grenzen sein. Bei fehlendem oder ungueltigem Asset bleibt eine Standardwaffe
verfuegbar. Das Animation Lab enthaelt eine eigene Grossschwert-Vorschau.

### D-026: Generierte Waffen werden als nicht vertrauenswuerdige Pakete importiert

Status: Bestaetigt

Ein generiertes Waffenasset besteht aus einem versionierten JSON-Manifest und genau
einer dort benannten PNG-Datei. Der Dateiadapter erlaubt keine Unterordner oder
absoluten Pfade. Vor dem Dekodieren gelten feste Grenzen fuer Manifest, Dateigroesse
und PNG-Abmessungen; danach werden Hochformat, Transparenz, sichtbarer Inhalt,
Bildrand, Griffpunkt und Darstellungswerte geprueft. Ein erfolgreiches Importergebnis
besitzt Sprite und Textur und gibt beide explizit frei.

Jeder Ablehnungsgrund fuehrt zu einem typisierten Ergebnis mit einer validierten
Standardwaffe. Der Kampf bleibt dadurch jederzeit spielbar. Moderation und die
inhaltliche Pruefung gegen die angeforderte Waffenklasse bleiben vor dem Download
im spaeteren Serveradapter; der Client vertraut trotzdem keinem gelieferten Paket.

### D-027: Waffenauftraege sind typisiert und anbieterunabhaengig

Status: Bestaetigt

`WeaponGenerationRequest` liegt im Unity-unabhaengigen Content-Modul und enthaelt nur
validierte Darstellungswuensche sowie technische Bildgrenzen. Freie Texte sind kurz
begrenzt; Palette, Leinwand, Bildrand und Griffbereich besitzen feste Invarianten.
Waffenklassen-ID, Rig-Profil und visuelle Seltenheit sind typisiert. Der optionale Variations-Seed dient
nur der Nachvollziehbarkeit und garantiert bei externen Modellen keine identische
Ausgabe.

Die stabile `WeaponClassId` wird von Anfrage, Import und Darstellung verwendet. Der
Katalog liefert eine kontrollierte Formbeschreibung an den Anbieteradapter, ohne
providerspezifische Felder in den Regelkern oder Unity zu tragen. Raritaet, Material
und Bildinhalt bleiben rein visuell und duerfen niemals Karten oder Schaden aendern.

### D-028: Waffenbilder werden ueber persistierte Jobs erzeugt

Status: Bestaetigt

`Game.Generation` koordiniert den serverseitigen Ablauf ohne Abhaengigkeit von Unity,
HTTP, Datenbank oder einem konkreten KI-Anbieter. Jeder Auftrag besitzt einen
persistierten Status und eine monoton steigende Revision. Moderation,
Kostenreservierung, Generierung, Validierung und Speicherung sind getrennte Ports.
Timeouts und Fehler werden in stabile Codes uebersetzt; interne Anbieterfehler werden
nicht als Diagnose gespeichert.

Job-Persistenz und Warteschlange bilden einen gemeinsamen Port. Ein konkreter Adapter
muss das Einreihen atomar speichern und Jobs ueber eine ablaufende Lease beanspruchen.
Dadurch gehen Auftraege nicht zwischen Datenbank und Queue verloren, parallele Worker
verarbeiten sie nicht doppelt und ein Worker-Absturz kann spaeter wiederaufgenommen
werden. Nur ein erfolgreich validiertes Ergebnis erhaelt eine dauerhafte
Assetreferenz; der Client prueft das Paket trotzdem erneut.

### D-029: Waffenklassen-Identitaet ist offen, Rig-Verhalten bleibt kontrolliert

Status: Bestaetigt

Waffenklassen werden nicht als abgeschlossenes Enum modelliert, sondern als validierte,
stabile `WeaponClassId` im versionierten `WeaponClassCatalog`. Der Katalog startet mit
Einhandschwert, Grossschwert und Stab. Er trennt die Inhaltsidentitaet vom endlichen
technischen `WeaponRigProfile` und vom Animationsprofil. Neue Waffenklassen koennen
dadurch in einem Inhaltsupdate ein bestehendes Rig und vorhandene Animationen nutzen.
Nur neue Bewegungssemantik erweitert Code und Animationen. Anfrage- und Manifestvertrag
verwenden dafuer Formatversion 2.

### D-030: Der Unity-Waffenklassen-Katalog wird atomar aus Daten geladen

Status: Bestaetigt

Der Unity-Client laedt Waffenklassen aus der versionierten Resource-Datei
`Content/weapon-classes.json`. Der Adapter uebersetzt die Daten vollstaendig in
`WeaponClassDefinition`-Objekte, bevor der Katalog sichtbar wird. Unbekannte Rig- oder
Figurenprofile, doppelte IDs und ungueltige Texte lehnen den gesamten Katalog ab.
Importer und Renderer teilen danach dieselbe unveraenderliche Kataloginstanz. Eine neue
Klasse mit vorhandenem Rig erhaelt automatisch ein neutrales Fallback-Visual und kann
ohne neuen Renderzweig durch ein generiertes Sprite ersetzt werden.

### D-031: Ausgeruestete Waffen bestimmen das Animationsprofil

Status: Bestaetigt

`WeaponAnimationProfileCatalog` bildet stabile `animationProfileId`-Werte auf konkrete
Bewegungsfamilien ab und prueft ihre Kompatibilitaet mit dem Waffen-Rig. Der
Animationsdirector waehlt das Profil ueber die tatsaechlich ausgeruestete Waffe des
Angreifers, nicht ueber dessen Figurenklasse. Einhandschwert, Grossschwert und Stab
verwenden eigene Profile; das Grossschwert besitzt langsamere Antizipation, staerkere
Trefferwirkung und einen eigenen Finisher. Eine neue Waffenklasse kann ein vorhandenes
Profil datengetrieben wiederverwenden. Nur eine neue Bewegungsfamilie erfordert neuen
Praesentationscode. Kampfregeln und berechneter Schaden bleiben unberuehrt.

### D-032: Der Kampf erhaelt Waffen ueber ein validiertes Visual-Loadout

Status: Bestaetigt

`WeaponVisualLoadout` ist ein unveraenderlicher Praesentationsvertrag fuer beide
Kampfteilnehmer. Vor dem Kampf wird jede Waffenklasse gegen die Charakterklasse ihres
Traegers validiert. Der Battle-Controller uebergibt danach die ausgewaehlten Visuals
explizit an den Animationsdirector. Standardwaffen und importierte KI-Waffen folgen so
demselben Weg; Domain, Match-Snapshot und Kartenlogik bleiben frei von Unity-Assets.

### D-033: Das Kampagneninventar speichert Waffenidentitaet, keine Bildobjekte

Status: Bestaetigt

`CampaignWeaponSnapshot` speichert Instanz-ID, Waffenklassen-ID, Visual-Asset-ID und
Anzeigename. `CampaignRunSnapshot` v2 enthaelt das Inventar und genau eine ausgeruestete
Instanz. Ein Wechsel ist nur auf der Kampagnenkarte erlaubt und wird sofort gespeichert.
Der Unity-Adapter loest die IDs erst vor dem Kampf in ein `WeaponVisualLoadout` auf;
fehlt ein spaeteres generiertes Asset lokal, bleibt die Standardwaffe seiner Klasse als
sicherer Ersatz erhalten. V1-Spielstaende werden beim Laden auf das Trainingsschwert
migriert.

### D-034: Kampagnenbelohnungen sind typisiert und teilen einen Auswahlpfad

Status: Bestaetigt

Ein Belohnungsknoten enthaelt genau drei `CampaignRewardDefinition`-Werte. Der Typ
bestimmt, ob die Auswahl eine Karten- oder Waffeninstanz erzeugt; Auswahl, Persistenz
und Bildschirm bleiben gemeinsam. Waffenbelohnungen referenzieren eine validierte,
fuer den Swordsman kompatible Waffenklasse sowie eine Visual-Asset-ID. Sie werden dem
Run-Inventar hinzugefuegt, aber nicht automatisch ausgeruestet. Der Spieler startet
im Prototyp nur mit dem Trainingsschwert und kann das Runen-Grossschwert ueber die
erste Beutewahl freischalten. Der Inhaltskatalog steigt dafuer auf `prototype-0.5`.

### D-035: Waffenseltenheit ist persistente Praesentation, keine Spielstaerke

Status: Bestaetigt

Jede Kampagnenwaffe besitzt eine validierte Seltenheit: `Common`, `Rare`, `Epic` oder
`Legendary`. Die Waffenklasse bestimmt weiterhin Rig und Animationsfamilie, die
`VisualAssetId` die konkrete eingebaute oder spaeter KI-generierte Variante. Seltenheit
und Variante duerfen keine Kampfwerte veraendern. `CampaignRunSnapshot` v4 speichert
die Seltenheit; v1 wird auf das Trainingsschwert und v2 auf `Common` migriert. Das
erste Runen-Grossschwert ist `Rare`, der Inhaltskatalog verwendet `prototype-0.6`.

### D-036: Generierte Waffen werden revalidiert und an den Run gebunden

Status: Bestaetigt

Der Client registriert nur heruntergeladene Waffenpakete, die den bestehenden
Manifest-, PNG-, Transparenz-, Klassen- und Spritevertrag vollstaendig bestehen. Die
Registry besitzt die Laufzeitressourcen und persistiert nur sichere relative
Paketreferenzen sowie validierte Metadaten. Die neueste Variante darf bei einem neuen
Run den reservierten Waffenbelohnungsplatz ersetzen. Der personalisierte Blueprint
traegt ihre `ContentVariantId`; `CampaignRunSnapshot` v4 speichert dieselbe ID. Beim
Fortsetzen wird exakt diese Variante rekonstruiert. Eine fehlende oder veraenderte
Variante macht den Stand sichtbar inkompatibel, statt unbemerkt eine andere Belohnung
einzusetzen. Ungueltige Pakete veraendern weder Registry noch Kampagne.

### D-037: Die Waffenschmiede trennt Vorschau und dauerhafte Registrierung

Status: Bestaetigt

Der Unity-Client bietet vor einem neuen Run eine eigene Waffenschmiede fuer die aktuell
Swordsman-kompatiblen Klassen und kuratierte Bildstile an. Der Client spricht dafuer
ausschliesslich den lokalen Loopback-Worker an. Ein Ergebnis wird zuerst mit dem
normalen Waffenimporter validiert und als temporaere Vorschau gehalten. Erst eine
ausdrueckliche Bestaetigung schreibt Manifest und PNG ueber die Registry in deren
kontrollierten Paketbereich. Abbruch, Stilwechsel und fehlgeschlagene Validierung
veraendern weder Dateisystemkatalog noch Kampagne. Die neue Variante gilt nur fuer neu
gestartete Runs; bestehende Runs behalten ihre gebundene `ContentVariantId`.

### D-038: Modelloutput muss auch eine aufrechte Einzelwaffen-Silhouette bilden

Status: Bestaetigt

Die Hintergrund- und Komponentenanalyse allein reicht nicht aus, weil mehrere generierte
Klingen durch eine gemeinsame Querform als eine verbundene Komponente erscheinen koennen.
Der Worker prueft deshalb zusaetzlich das Seitenverhaeltnis der sichtbaren Alpha-Silhouette.
Zu breite Ergebnisse werden als `422 invalid_output` abgelehnt und duerfen erneut erzeugt
werden. Der Unity-Client unterscheidet diesen erwartbaren Qualitaetsfehler von einem
unerreichbaren Worker und wartet wegen CPU-Offloading auf 8-GB-Karten bis zu fuenf Minuten.

### D-039: LoRA-Training beginnt mit einem versionierten, geprueften Datensatz

Status: Bestaetigt

Rohbilder werden nicht direkt an ein Trainingsskript uebergeben. Eine lokale
Vorbereitungspipeline validiert pro Waffenklasse Hintergrund, Einzelobjekt-Silhouette,
sichtbare Aufloesung und Inhaltsduplikate. Sie erzeugt unveraenderlich einen neuen,
normalisierten Datensatz samt Captions, Manifest und Ablehnungsbericht; Quelldaten
bleiben unberuehrt. Absolute Benutzerpfade, Rohbilder und Trainingsdaten gelangen nicht
in Git. Dadurch bleiben Datenkuratierung, Training und spaetere Inferenz austauschbare
Schritte mit nachvollziehbaren Grenzen.

### D-040: Der erste Trainingssatz wird aus eigenen Komponenten erzeugt

Status: Bestaetigt

Der LoRA-Prototyp startet mit deterministisch erzeugten Originalgrafiken statt einer
unklar lizenzierten Internetsammlung. Klinge, Parierstange, Griff, Knauf und Farbthema
werden unabhaengig kombiniert; Seed, Generatorversion, Komponenten und Bildhash werden
lokal protokolliert. Die erzeugten Quellen durchlaufen danach unveraendert dieselbe
Datensatzpruefung wie spaetere eigene oder CC0-lizenzierte Bilder. Diese Basis maximiert
Herkunftssicherheit und Reproduzierbarkeit, ohne externe Referenzen dauerhaft
auszuschliessen.

### D-041: Das 8-GB-LoRA-Profil cached unveraenderliche SDXL-Merkmale

Status: Bestaetigt

Der Trainingsplan validiert Datensatzdateien und bindet sie ueber einen Inhaltsfingerabdruck.
VAE-Latents und die Ausgaben beider Textencoder werden einmal vorab berechnet und sicher
gespeichert. Im Trainingslauf verbleibt nur das FP16-UNet mit Rank-8-LoRA-Adaptern auf
der GPU; das Basismodell und die Textencoder werden nicht trainiert. Atomare Checkpoints
enthalten Adapter-, Optimizer-, Loss-Scaler- und Zufallszustand und duerfen nur mit dem
identischen Plan fortgesetzt werden. Das Profil wurde mit einem echten Rueckwaertsschritt
und anschliessend mit einem vollstaendigen 800-Schritt-Lauf bei maximal 5,295 GB VRAM
auf der RTX 2070 Super verifiziert.

### D-042: LoRA-Artefakte sind hashgebunden und bleiben hinter der Engine-Grenze

Status: Bestaetigt

Der lokale Worker laedt ein Waffen-LoRA nur zusammen mit seinem abgeschlossenen
Trainingsbericht. Basismodell, Triggerwort, Schrittzahl, Dateigroesse und SHA-256 der
Gewichte werden vor der Modellinitialisierung validiert. Das LoRA erweitert denselben
`SdxlWeaponEngine`; Serververtrag, Unity-Import und Kampfregeln bleiben unveraendert.
Der reproduzierbare A/B-Test mit Seed 42 bestaetigt den Nutzen gegenueber SDXL Base,
waehrend die geringe Trefferquote des ersten Trainingsstands weitere Kandidaten und
strikte Qualitaetspruefungen erfordert. LoRA-Staerke `1.0` ist deshalb der vorlaeufige
Inferenzstandard, kein festgeschriebener Balancing- oder Kunstparameter.

### D-043: Kandidatenwiederholung reagiert nur auf Bildqualitaet

Status: Bestaetigt

Der lokale Worker versucht pro Waffenauftrag standardmaessig hoechstens vier
deterministisch abgeleitete Seeds. Der angeforderte Seed bleibt Versuch eins; der
erfolgreiche Seed und die benoetigte Versuchszahl werden zurueckgegeben. Nur ein durch
die Bildqualitaetsgrenze verworfener Kandidat startet einen neuen Versuch. Betriebs-,
GPU-, Timeout- und Auslastungsfehler werden unveraendert sofort gemeldet. Die
Wiederholung liegt als Decorator hinter dem stabilen HTTP-Vertrag und veraendert weder
Unity-Import noch Spielregeln.

### D-044: Die Schmiede zeigt Aktivitaet, aber keinen erfundenen Fortschritt

Status: Bestaetigt

Die lokale HTTP-Schnittstelle liefert erst das fertige Ergebnis und streamt keinen
belastbaren Zwischenstand. Die Unity-Schmiede zeigt deshalb waehrend der Inferenz eine
animierte Aktivitaet und wechselnde Erklaerungen, jedoch keine Prozentanzeige. Eingaben
sind in dieser Phase gesperrt. Abbruch und Screenwechsel invalidieren den laufenden
Callback, sodass eine spaete Antwort weder eine versteckte Ansicht noch einen neueren
Entwurf ueberschreiben kann. Nach Erfolg werden verwendeter Seed und Kandidatenversuch
aus den Worker-Headern validiert und fuer die Vorschau nachvollziehbar gehalten.

### D-045: Kampagnen-KI komponiert nur aus geprueften Mechanikvorlagen

Status: Bestaetigt

Ein Kampagnenanbieter darf Knoten benennen, bekannte Begegnungen auswaehlen und einen
gerichteten Pfad vorschlagen. Belohnungen werden nur ueber stabile Vorlagen-IDs
referenziert; Kartenwerte, Waffenklasse, Visual-ID und Seltenheit kopiert der Compiler
aus dem versionierten Inhaltskatalog. Der Entwurf wird unabhaengig vom Anbieter als
unvertraut behandelt und gegen Umfang, Referenzen, Bossanzahl, Belohnungsanzahl,
Erreichbarkeit und Zyklen geprueft. Nach hoechstens einem Reparaturversuch wird bei
jedem Fehler die bereits validierte Standardkampagne verwendet. Ein KI-Ausfall kann
dadurch weder Regeln veraendern noch einen Run unspielbar machen.

### D-046: Lokale Kampagnentexte laufen hinter einem Ollama-kompatiblen Adapter

Status: Bestaetigt

Unity kennt weder ein konkretes Sprachmodell noch dessen Python-Bibliotheken. Ein
loopback-beschraenkter C#-Adapter sendet den versionierten Auftrag und einen begrenzten
Katalog erlaubter Encounter- und Belohnungsvorlagen an den lokalen Worker. Der Worker
kann deterministisch oder ueber Ollama arbeiten; erster Modellkandidat ist das
quantisierte Open-Weight-Modell `qwen3:4b`. Anbieter, Modell und Request-ID werden in
jedem Entwurf mitgefuehrt. Die Ausgabe bleibt unvertrauenswuerdig und wird erst nach der
unabhaengigen C#-Validierung zu Spielinhalt. Ein Wechsel von Modell oder lokaler Runtime
veraendert dadurch weder Domain noch Application Layer.

Der erste lokale Modellstand erzeugt keine freie Graphstruktur. Der Worker bestimmt aus
der angeforderten Laenge eine gueltige Folge aus Kampf-, Belohnungs-, Elite- und
Boss-Slots sowie kontrollierte Verzweigungen. Das Modell darf nur Namen sowie pro Slot erlaubte Encounter- und
Belohnungsvorlagen waehlen. Diese Trennung wurde notwendig, weil ein kleines Modell trotz
korrektem JSON-Schema semantisch unerreichbare Knoten erzeugen kann. Verzweigte KI-Graphen
mit frei erfundener Topologie benoetigen deshalb spaeter eine eigene, staerkere Planungs-
und Evaluationsstufe.

### D-047: Generierte Knotennamen besitzen eine technische Qualitaetsgrenze

Status: Bestaetigt

Der Sprachmodell-Prompt fordert fuer jeden Slot einen eindeutigen, thematischen Namen
in der Sprache des Kampagnenthemas und beschreibt die Aufgabe getrennt fuer Kampf-,
Belohnungs-, Elite- und Bossknoten. Die Anweisung allein gilt nicht als Schutz: Der
autoritative `CampaignDraftCompiler` normalisiert alle Namen, lehnt Wiederholungen sowie
kopierte Encounter-Anzeigenamen ab und fordert ueber stabile Fehlercodes genau einen
Reparaturversuch an. Dadurch koennen auch spaetere Modelle oder Prompts keine Route mit
offensichtlich wiederverwendeten Katalognamen freigeben.

### D-048: Knotenbeschreibungen sind persistente Praesentation ohne Regelwirkung

Status: Bestaetigt

Jeder Kampagnenknoten besitzt neben seinem kurzen Namen genau eine atmosphaerische
Beschreibung mit hoechstens 160 Zeichen. Der lokale Modelladapter erzeugt sie in der
explizit angeforderten BCP-47-Sprache, darf darin aber keine Schadens-, Karten- oder
Balancewerte nennen.
Der Text wird validiert, mit generierten Blueprints gespeichert und auf der Karte
angezeigt; Kampfregeln lesen ihn niemals. Alte Archive ohne dieses additive Feld nutzen
den Knotennamen als sichere Anzeigeersetzung. Die Worker-Schnittstelle wechselt wegen
des dort verpflichtenden Feldes explizit auf Formatversion 2.

### D-049: Routenauswahl und Knotenbetreten sind zwei getrennte Aktionen

Status: Bestaetigt

Ein Tipp auf einen Routenknoten aendert ausschliesslich den lokalen UI-Zustand und zeigt
Name, Typ, Beschreibung sowie eine grobe Belohnungskategorie. Erst ein separater
Aktionsknopf ruft den Kampagnenservice auf und veraendert den Run. Auch gesperrte Knoten
duerfen angesehen werden, ihr Aktionsknopf bleibt jedoch deaktiviert. Damit verhindert
die Smartphone-Oberflaeche versehentliche Starts, ohne Auswahlzustand oder UI-Details in
den Domain-Snapshot zu schreiben.

### D-050: Die Knotenvorschau leitet ihre Optik aus dem validierten Knotentyp ab

Status: Bestaetigt

Die Vorschaukarte besitzt zentrale Farben fuer Kampf, Belohnung, Elite und Boss. Eine
kleine Stickfigure-Silhouette mit Waffe kennzeichnet Kampfknoten; Belohnungsknoten
verwenden ein Truhensymbol. Diese Greybox-Grafiken werden aus einfachen Unity-UI-
Elementen aufgebaut und benoetigen keine Texturimporte. Die Darstellung liest nur den
bereits validierten `CampaignNodeKind` und fuehrt weder neue Inhaltswerte noch
Regelverzweigungen ein. Spaetere Art-Assets koennen dadurch hinter derselben ViewModel-
Grenze ausgetauscht werden.

### D-051: Die Kampagnenkarte rendert einen gerichteten Graphen aus dem Blueprint

Status: Bestaetigt

Die mobile Karte leitet Ebenen, Spalten und Verbindungslinien ausschliesslich aus den
Knoten und `NextNodeIds` des validierten `CampaignBlueprint` ab. Einstiegsknoten liegen
oben, Fortschritt verlaeuft nach unten und parallele Knoten einer Ebene werden auf
getrennte Spalten verteilt. Das Layout besitzt keine Kenntnisse ueber konkrete
Prototyp-IDs und unterstuetzt dadurch spaetere Verzweigungen ohne neue UI-Sonderfaelle.
Eine scrollbare Viewport-Grenze verhindert, dass lange Routen auf kleinen Displays
abgeschnitten werden. Zyklen und unbekannte Kanten werden defensiv abgewiesen, obwohl
bereits die Domaene nur gueltige Graphen freigibt.

### D-052: Generierte Verzweigungen verwenden deterministische Diamantpfade

Status: Bestaetigt

Der lokale Worker ersetzt Teile seiner sicheren linearen Grundstruktur durch
kontrollierte Diamanten: Ein Knoten oeffnet zwei Alternativen, beide fuehren in denselben
Folgeknoten zurueck. IDs, Kanten und Zusammenfuehrung werden weiterhin vom Worker und
nicht vom Sprachmodell erzeugt. Waehlt der Spieler einen Zweig, entfernt `CampaignRun`
den Geschwisterzweig aus der Verfuegbarkeit. Dadurch ist genau eine Alternative noetig,
alle Knoten bleiben graphisch erreichbar und die bestehende Snapshot-Struktur benoetigt
keine neue Version.

### D-053: Kontrollierte Zweige sind sichere Route oder Elite-Risikoroute

Status: Bestaetigt

Jeder generierte Diamant bietet einen normalen Kampf als sichere Route und einen
Elitekampf als Risikoroute an. Der Elitekampf verwendet weiterhin nur einen im
Inhaltskatalog freigegebenen Encounter und besitzt genau eine vertrauenswuerdige
Belohnungsvorlage. Nach einem Sieg wird diese Belohnung automatisch vergeben; beide
Zweige treffen sich danach an derselben regulaeren Beutewahl. Die lokale KI darf Namen,
Beschreibung und die konkrete Vorlage aus der Allowlist waehlen, aber weder Risiko,
Anzahl, Seltenheit noch Karten- oder Waffenwerte erfinden. Karte und Knotenvorschau
kennzeichnen beide Alternativen vor dem Betreten explizit.

### D-054: Automatische Elitebelohnungen erhalten einen bestaetigten Reveal

Status: Bestaetigt

Nach einem gewonnenen Elitekampf vergibt die Domaene den Bonus atomar zusammen mit dem
Kampfsieg. Der Controller speichert den bereits aktualisierten Run, bevor er einen
eigenen Reveal-Bildschirm mit Name und Typ der tatsaechlich erhaltenen Karte oder Waffe
zeigt. Erst eine ausdrueckliche Weiter-Aktion kehrt zur Route zurueck. Der Reveal bleibt
reiner Praesentationszustand und wird nicht im Snapshot gespeichert: Wird die App genau
dort beendet, ist die Belohnung trotzdem vorhanden und der Run kann sicher auf der Karte
fortgesetzt werden.

### D-055: Der Belohnungs-Reveal besitzt austauschbare Praesentations-Cues

Status: Bestaetigt

Der Elite-Reveal leitet Farbe, Symbol und Audio-Cue ausschliesslich aus dem bereits
validierten `CampaignRewardKind` ab. Karten erscheinen goldfarben mit Kartensymbol und
kurzem aufsteigendem Klang, Waffen violett mit Waffensymbol und metallischem Klang. Eine
kurze unskalierte Einfederungs- und Leuchtanimation bleibt in der Unity-View und hat
keinen Einfluss auf Run-Zustand oder Regeln. Die zur Laufzeit erzeugten Klaenge sind
bewusst nur Prototyp-Platzhalter hinter einer eigenen Audio-Grenze und koennen spaeter
durch importierte Sound-Assets ersetzt werden.

### D-056: Die Routenhistorie wird aus dem bestehenden Run projiziert

Status: Bestaetigt

Die Kampagnenkarte kennzeichnet abgeschlossene Knoten und Kanten als gewaehlten Weg.
Sobald sich der Spieler an einer Verzweigung entschieden hat, werden die exklusiven
Knoten des anderen Zweigs abgedunkelt und als aufgegeben markiert. Gemeinsame
Zusammenfuehrungsknoten bleiben dabei Teil der aktiven Route. Dieser Zustand wird in
der Unity-Praesentationsschicht aus dem validierten `CampaignBlueprint` und der
geordneten Liste abgeschlossener Knoten abgeleitet. Weder Domaenenregeln noch
Snapshot-Format erhalten dafuer redundante Felder.

### D-057: Routenzustaende werden nicht allein durch Farbe vermittelt

Status: Bestaetigt

Die Kampagnenkarte zeigt eine kompakte Legende und kombiniert Farbe immer mit Symbol
und Text fuer verfuegbar, gesperrt, gewaehlt und aufgegeben. Die Knotenvorschau nennt
einen aufgegebenen Zweig dauerhaft `ROUTE AUFGEGEBEN`, statt ihn wie einen nur
voruebergehend gesperrten Knoten zu behandeln. Damit bleiben Status und Konsequenz
auch auf kleinen Displays und ohne sichere Farberkennung eindeutig.

### D-058: Kartenfortschritt wird nur bei echten Zustandsaenderungen inszeniert

Status: Bestaetigt

Die Unity-View vergleicht die letzte sichtbare Routenprojektion mit dem neuen Zustand.
Nach echtem Fortschritt leuchten gewaehlte Knoten und Kanten zuerst auf, aufgegebene
Zweige dunkeln danach ab und neue Ziele werden zuletzt hervorgehoben. Die scrollbare
Karte fuehrt dabei weich zum naechsten verfuegbaren Knoten. Das Oeffnen einer Vorschau
startet die Sequenz nicht erneut. Sichere und riskante Zweige verlangen ausserdem eine
explizit beschriftete Auswahlaktion, bevor der Kampf beginnt. Animation und Fokus
bleiben reine Praesentation und veraendern keinen Kampagnenzustand.

### D-059: Kampagnenlaenge besitzt ein autoritatives Kompositionsbudget

Status: Bestaetigt

Kurz, Standard und Lang erlauben jeweils 4-6, 7-9 und 10-12 Knoten sowie genau einen,
zwei oder drei gemeinsame Belohnungsknoten. Dieselben Zahlen begrenzen Elitepfade und
automatische Eliteboni. Jeder vollstaendige Weg zum Boss muss die vorgesehene Anzahl
regulaerer Belohnungsknoten passieren. Der `CampaignDraftCompiler` prueft diese Regeln
nach der Graphvalidierung erneut. Modellprompt, Anbieter und Schwierigkeitswahl koennen
das Budget nicht erhoehen; sie waehlen nur aus bereits erlaubten Inhalten.

### D-060: Der Run-Abschluss ist eine reine Praesentationsprojektion

Status: Bestaetigt

Nach Sieg oder Niederlage projiziert der Unity-Client den tatsaechlich genommenen Weg
in seiner Reihenfolge aus dem validierten Blueprint und dem bestehenden Run. Bei einer
Niederlage erscheint der aktuelle, nicht geschaffte Kampf als letzter Wegpunkt.
Deckgroesse, Waffenanzahl und ausgeruestete Waffe werden aus dem finalen Run-Zustand
gelesen. Die Zusammenfassung speichert keine redundanten Statistiken und veraendert
weder Snapshot-Format noch Kampagnenregeln. Dadurch bleiben spaetere
Ergebnisanimationen und weitere Statistiken austauschbare Praesentation.

### D-061: Waffenmechaniken sind validierte Effektbausteine statt KI-Regeln

Status: Bestaetigt

Die generative KI gestaltet weiterhin nur Name, Beschreibung und Bild einer Waffe.
Kampfwerte entstehen aus einem autoritativen Seltenheitsbudget und typisierten
Effektdefinitionen fuer Zusatzschaden, Lebensraub und Heilung. Das erste Klassenprofil
gibt Einhandschwertern Praezisionsschaden bei leichten Angriffen, Grossschwertern
Wuchtschaden bei schweren Angriffen und Staeben Lebensraub bei Klassenangriffen.
Waffeneffekte werden nur nach einem weder gekonterten noch geblockten Treffer angewendet
und als eigene Domain-Ereignisse gespeichert. Der Matchsnapshot haelt das aufgeloeste
Profil fest, damit Katalogaenderungen laufende Matches und Replays nicht veraendern.

### D-062: Waffen-Builds und Statusschaden bleiben deterministisch

Status: Bestaetigt

Jede Kampagnenwaffe traegt einen erlaubten Build-Schluessel fuer Kraft, Krit, Blutung,
Gift oder Lebensraub. Der Inhaltskatalog uebersetzt ihn zusammen mit der Seltenheit in
validierte Effektdefinitionen; KI-Ausgaben duerfen weder eigene Schluessel noch Werte
einschleusen. Krit wird bei jedem dritten erfolgreichen, nicht geblockten Treffer
ausgeloest und verwendet keine Zufallszahl. Blutung und Gift ticken am Rundenende:
Blutung verfaellt vollstaendig, Gift verliert einen Stapel. Trefferzaehler und
Statusstapel liegen in `PlayerState` und Matchsnapshot v7, waehrend Ereignisse die
Darstellung und Replays versorgen. So bleiben Speichern, Wiederholung und spaetere
Balance-Simulationen reproduzierbar.

### D-063: Die Schmiede bindet den Build ausserhalb der Bild-KI

Status: Bestaetigt

Die Waffenschmiede bietet Kraft, Krit, Blutung, Gift und Lebensraub als dritte
Auswahlachse neben Waffenklasse und Bildstil an. Ein Wechsel verwirft die temporaere
Vorschau, damit bestaetigtes Bild und Mechanik nicht auseinanderlaufen. Der Build wird
nicht an den Bildworker gesendet, sondern als validierter Schluessel im
`WeaponForgeDraft` und `GeneratedWeaponVariantRegistry` v2 gebunden. Registry-v1-
Eintraege migrieren auf `power`. Die daraus erzeugte Kampagnenbelohnung uebernimmt den
Schluessel unveraendert; Zahlen und Effektdefinitionen stammen weiterhin allein aus
dem autoritativen Inhaltskatalog.

### D-064: Waffen-Builds besitzen getrennte, ereignisgesteuerte VFX

Status: Bestaetigt

Krit, Blutung und Gift verwenden am Treffpunkt jeweils eine eigene visuelle Sprache:
Krit erzeugt einen hellen radialen Einschlag, Blutung fallende rote Schlieren und Gift
aufsteigende gruene Partikel mit violettem Kern. Lebensraub bleibt als gerichteter
Rueckfluss vom Ziel zum Angreifer lesbar. Alle Formen stammen aus festen, beim Aufbau
erzeugten Pools. Der `CombatAnimationDirector` waehlt sie ausschliesslich anhand der
bereits aufgeloesten `CombatEffectCue`s; die Effekte fuehren keine Kampfregeln aus und
koennen spaeter durch Partikel oder Shader ersetzt werden.

### D-065: Statusanzeigen sind eine wiederherstellbare Event-Projektion

Status: Bestaetigt

Blutung und Gift werden als dauerhafte Stapelanzeigen direkt ueber der betroffenen
Figur dargestellt. Der Wiedergabestart uebernimmt den Zustand vor der aufgeloesten
Runde; danach aktualisieren ausschliesslich `StatusEffectApplied` und
`StatusEffectTriggered` die Anzeige. Rundenend-Schaden besitzt eine eigene
Praesentationsphase und wird nicht dem vorherigen Waffentreffer zugerechnet. Die View
haelt damit nur den fuer die laufende Animation rekonstruierten Zustand und trifft
keine Regelentscheidung.

### D-066: Das Animationslabor erzeugt Build-Vorschauen ueber echte Regeln

Status: Bestaetigt

Krit, Blutung, Gift und Waffen-Lebensraub sind als eigene Szenarien im Combat
Animation Lab verfuegbar. Seltenheit, Waffenprofil, Trefferzaehler, Statusaufbau und
Rundenend-Ticks stammen aus denselben Domain- und Content-Komponenten wie im echten
Kampf. Krit spielt deshalb eine vollstaendige Kette bis zum dritten Treffer; Blutung
und Gift zeigen Aufbau sowie Abklingen am Rundenende. Das Szenarioraster besitzt zwei
Spalten, damit weitere Build- und Waffenklassen-Vorschauen ohne eine ueberlange
Steuerleiste ergaenzt werden koennen.

### D-067: Waffenmechaniken werden aus dem ausgeruesteten Profil beschrieben

Status: Bestaetigt

Planungsbildschirm, Kampagnenauswahl und animierte Kampf-HUD leiten Waffenname und
Effektbeschreibung aus demselben `WeaponCombatProfile` ab. Angezeigte Zahlen werden
nicht erneut in einzelnen Views hinterlegt. Dadurch bleiben Texte bei einer spaeteren
Balanceaenderung konsistent und neue typisierte Effekte benoetigen nur eine zentrale
Darstellungszuordnung. Die Beschreibung ist reine Praesentation und wird nie zur
Auswertung eines Treffers verwendet.

### D-068: Karten-Waffen-Synergien referenzieren Tags statt Karten-IDs

Status: Bestaetigt

Karten besitzen optionale, validierte Rollen-Tags. Eine Waffen-Synergie referenziert
genau einen solchen Tag und genau einen Effekt desselben `WeaponCombatProfile`.
Der Resolver erhoeht nur den Effektbetrag eines erfolgreichen, ohnehin ausgeloesten
Waffeneffekts; Konter und Schildblock bleiben vorgeschaltet. Kraft reagiert auf Wucht,
Krit auf Praezision, Blutung auf Mehrschlag, Gift auf Toxisch und Lebensraub auf
Vampirisch. Die Zuordnung stammt aus dem autoritativen Inhaltskatalog, wird im
Matcharchiv gespeichert und in Planung sowie Kampf-HUD aus demselben Profil beschrieben.
Neue Karten koennen dadurch einem Build beitreten, ohne Resolvercode oder bekannte
Karten-IDs zu ergaenzen. Generative KI darf weiterhin nur bekannte Karten und Tags
referenzieren, aber keine Synergiewerte erzeugen.

### D-069: Kampf-Audio ist ein austauschbares Datenprofil

Status: Bestaetigt

Sound-Routing, Pitch-Tuning, Lautstaerken, Poolgroesse und Clip-Varianten liegen im
`CombatAudioSettingsAsset`. Der `CombatAudioCatalog` leitet weiterhin nur aus bereits
aufgeloester Choreografie einen abstrakten Cue ab; das Profil bestimmt dessen konkrete
Wiedergabe. Leere Cliplisten fallen auf die deterministisch erzeugten Prototypklaenge
zurueck. Importierte Audiodateien koennen dadurch einzeln, in Varianten oder auch
vollstaendig deaktiviert werden, ohne Animationszeitpunkte oder Kampfregeln zu aendern.

### D-070: Die mobile Kampfplanung verwendet primaer Querformat

Status: Bestaetigt

Planung und Kampfaufloesung verwenden auf Smartphones primaer ein 16:9-Querformat.
Die erste Greybox wird mindestens gegen 1280 x 720 und vorhandene Safe Areas geprueft.
Im Planungszustand besitzen die zehn eigenen Felder Vorrang vor der dekorativen
Kampfbuehne; Handkarten und Basisaktionen teilen eine umschaltbare Auswahlzone. Die
Kampfbuehne erhaelt den gesamten Bildschirm erst bei der Sequenzaufloesung. Portrait-
Profile bleiben technisch verfuegbar, sind aber nicht die Referenz fuer die zehn
gleichzeitig sichtbaren Planungsfelder.

### D-071: Die Kampfaufloesung verwendet die Kino-Hierarchie

Status: Bestaetigt

Die normale Kampfaufloesung gibt den gesamten 16:9-Bildschirm an Figuren, Kamera und
Trefferinszenierung. Waehrend eines aktiven Beats bleiben weder Lebenspunkte noch
Runde, Kartenvergleich, Combozaehler oder Steuerbuttons permanent sichtbar.
Lebenspunkte und Status erscheinen nur bei einer echten Aenderung als kurzer Impuls;
Pause und Tempo werden erst durch Beruehrung eingeblendet. Konter werden primaer durch
Augenblitz, Kontaktreaktion und den sichtbaren Wechsel des Angreifers vermittelt.
Eine taktische Variante mit Vergleichskarten und Ereignisleiste bleibt fuer Replay,
Animation Lab oder Barrierefreiheit moeglich, ist aber nicht die Standardansicht.

### D-072: Jeder Kampf-Beat verwendet einen datengetriebenen Acht-Phasen-Vertrag

Status: Bestaetigt

Engagement, Anticipation, Strike, HitStop, Contact, Reaction, Recovery und Settle
bilden die gemeinsame Timeline aller Waffen- und Zauberprofile. Leichte Angriffe,
schwere Angriffe, Folgeaktionen und Finisher besitzen messbare relative Pacing-Regeln;
laufende Ketten kuerzen Engagement und Settle. Ein Konter betont Kontakt und Reaktion,
fuegt aber keine feste Wartezeit hinzu. Die Werte liegen in der Motion Library und
beeinflussen ausschliesslich Praesentation, niemals Schaden, Initiative oder Zeiger.

### D-073: Kampfsteuerung bleibt temporaer und ausserhalb der Matchlogik

Status: Bestaetigt

Ein Tippen auf die freie Kampfbuehne blendet ein kompaktes Overlay mit Pause und
Tempo ein. Es verschwindet nach 2,5 Sekunden ohne Eingabe automatisch; waehrend einer
Pause bleibt Fortsetzen sichtbar. Pause friert nur Animationszeit und den kampfeigenen
Audio-Pool ein. Die vollstaendig vorausberechnete Sequenz, der Matchzustand und alle
Positionszeiger bleiben unveraendert. Tempostufen und Darstellung liegen im
`CombatPresentationStyleAsset`, damit spaetere Stufen oder ein Ueberspringen-Knopf
ohne Eingriff in Regeln und Aufloesung ergaenzt werden koennen. Bei der kleinsten
Landscape-Referenz bleiben die beiden Touchziele mindestens 48 Bildschirm-Pixel hoch
und ihre Beschriftung mindestens 14 Bildschirm-Pixel gross.

### D-074: Kombos verwenden modulare Phrasen mit gezielten Signaturketten

Status: Bestaetigt

Die Kampfaufloesung erstellt nicht fuer jede moegliche Folge eine vollstaendige
Sonderanimation. Der allgemeine Pfad kombiniert Opener, Folgeangriffe, Uebergaenge,
Finisher und gekoppelte Verteidigerreaktionen aus den Profilen der Waffenklasse.
Besonders wichtige exakte Angriffsmuster duerfen eine datengetriebene Signatur mit
einer Phrasenrolle pro Beat besitzen. Die erste Signatur ist `Leicht x5` fuer das
Einhandschwert mit Rush-Einstieg, Kreuzschnitt, Launcher, Luftfolge und
Bodenabschluss. Nicht unterstuetzte Waffen fallen deterministisch auf ihre modularen
Slots zurueck. Animationen konsumieren weiterhin nur vorausberechnete Beats und
veraendern weder Schaden noch Initiative oder Positionszeiger.

### D-075: Signaturposen bleiben ueber Beat-Grenzen kontinuierlich

Status: Bestaetigt

Jeder Beat einer Signaturkette darf die Phrasenrolle seines direkten Nachfolgers
tragen. Der Animations-Layer nutzt diese reine Praesentationsinformation, um
gekoppelte Zielposen waehrend kurzer Settle- und Recovery-Phasen zu halten. Dadurch
fallen hochgeschleuderte Figuren zwischen Launcher und Luftfolge nicht auf den Boden.
Die Buehnenverschiebung bleibt Teil des Bewegungsprofils; die erste `Leicht x5`-Kette
begrenzt sie auf die beiden Eroeffnungstreffer. Im Animation Lab wird die
Szenarioauswahl waehrend einer laufenden Vorschau ausgeblendet, damit sie keinen
Kaempfer verdeckt.

### D-076: Leichte Schwertangriffe sind visuelle Drei-Hieb-Mikrokombos

Status: Bestaetigt

Inspiriert vom schnellen, klar lesbaren Kampfrhythmus von `One Finger Death Punch`
besteht ein leichter Einhandschwert-Angriff aus drei schnellen, abwechselnden
Schwertschwuengen. Diese Schwuenge sind Unterphasen desselben vorausberechneten
Combat Beats und erzeugen weder zusaetzlichen Schaden noch weitere Konter- oder
Zeigerpruefungen. Die Schwungzahl liegt im Bewegungsprofil; Grossschwert, Stab,
schwere Angriffe und Klassenangriffe bleiben vorerst bei einem Schwung. Damit kann
jede Waffenklasse spaeter eine eigene visuelle Taktung erhalten, ohne Domain oder
Aufloesungslogik zu veraendern.

### D-077: Kampfstickfiguren verwenden schwarze, klassenspezifische Silhouetten

Status: Ersetzt durch D-081

Die Figuren orientieren sich an der klaren, ueberzeichneten Lesbarkeit klassischer
Stickman-Kampfspiele. Kopf und Glieder bilden eine nahezu schwarze, geschlossene
Silhouette. Interne Gelenke bleiben fuer Animationen erhalten, werden aber durch
gleichfarbige Ueberlappungen verborgen; sichtbare Rig-Kreise und separate Faeuste
entfallen. Nur ein schmaler Identitaetsring am Kopf traegt die Spieler- beziehungsweise
Gegnerfarbe. Der Swordsman verwendet eine kraeftigere, kompaktere Silhouette, der Dark
Mage eine schmalere und laengere. Beide teilen denselben Rig-Vertrag und Waffen-Socket.
Proportionen und Identitaetsring liegen im Presentation-Asset und veraendern weder
Animationsphrasen noch Kampfregeln.

### D-078: Mehrfachhiebe werden als synchronisiertes Duellpaar dargestellt

Status: Bestaetigt

Angreifer und Verteidiger werden innerhalb einer Strike-Phase von einer gemeinsamen
`CombatDuelTimeline` abgetastet. Jeder rein visuelle Teilschlag besitzt dadurch eine
passende Zielreaktion, Kontaktbetonung und wechselnde Reaktionsrichtung. Die Reaktion
ist Teil der Darstellung desselben bereits entschiedenen Combat Beats; sie erzeugt
weder weiteren Schaden noch zusaetzliche Konter- oder Zeigerpruefungen. Besondere
Launcher- und Luftphrasen behalten ihre explizite Zielinszenierung und werden nicht
durch die Standard-Duellreaktion ueberschrieben.

### D-079: Duel V2 kompiliert die ganze Runde statt einzelne Clips zurueckzusetzen

Status: Bestaetigt

Der bisherige RectTransform-Kampfplayer bleibt voruebergehend als inaktiver Legacy-Code
bestehen. Seine Beat-Coroutines und `ResetPose`-Uebergaenge werden nicht weiter zum finalen
Duellsystem ausgebaut. `DuelV2TimelineCompiler` uebersetzt stattdessen die vollstaendige,
bereits aufgeloeste `CombatSequence` vor der Wiedergabe in eine durchgehende Zwei-Figuren-
Timeline. Jeder Cue uebernimmt Position und Pose exakt vom vorherigen Cue. Ein Konter endet
fuer den Verteidiger in `CounterReady`; der folgende Angriff kann unmittelbar aus dieser Pose
beginnen. Der abschliessende Settle-Cue haelt den letzten Kampfzustand und besitzt keinen
Ruecksprung auf Home-Positionen. Die spaetere sichtbare Umsetzung verwendet zwei Figuren auf
einer festen 2D-Duellbuehne; es gibt keine von links oder rechts nachrueckenden Gegner.

### D-080: Duel V2 verwendet eine isolierte Weltbuehne mit gemeinsamem Takt

Status: Bestaetigt

Der erste sichtbare Duel-V2-Pfad rendert genau zwei SpriteRenderer-basierte Weltfiguren mit
einer orthografischen Kamera in eine eigene Vorschauflaeche. Beide Figuren werden pro Frame
aus demselben Cue und derselben Uhr abgetastet; Angreiferbewegung, Zielreaktion,
Kontaktbetonung und Kamerakick koennen dadurch nicht gegeneinander driften. Ein leichter
Angriff besitzt drei rein visuelle Kontakte innerhalb desselben Regel-Beats. Die Weltbuehne
belegt waehrend der Sequenz den gesamten HUD-freien Kampfbereich.

### D-081: Vollstaendige Spriteframes ersetzen das Charakter-Rig

Status: Bestaetigt

Jeder sichtbare Poseframe eines Kaempfers besteht aus genau einem vollstaendigen
Stickfigure-Sprite. Es gibt im aktiven Animationspfad keine Bones, separaten Gliedmassen
oder prozedurale Gelenkrotation. `DuelSpriteClip` waehlt diskrete Frames; die gemeinsame
Ganzrunden-Timeline bestimmt nur Zeitpunkt, Buehnenposition, Kontakte und Kamera. Die Waffe
bleibt als zweiter SpriteRenderer getrennt und wird durch Griffpunkt-Metadaten des Frames
positioniert. Dadurch bleiben validierte, auch KI-generierte Waffenbilder austauschbar.
Animationslabor und regulaere Kampfaufloesung verwenden denselben Sprite-Player. Die aktuell
zur Laufzeit erzeugten Ganzkoerperbilder sind ausschliesslich Platzhalter fuer spaetere
authorbare PNG-Sprite-Sheets.

### D-082: Figuren verwenden einen schlanken klassischen Linienkoerper

Status: Bestaetigt

Swordsman und Dark Mage verwenden keine anatomisch ausgeformten oder muskuloesen
Silhouetten. Der bestaetigte Stil besteht aus einem grossen runden Kopf, einem schmalen
Torso-Strich sowie langen, nahezu gleichmaessig dicken Armen und Beinen mit abgerundeten
Enden. Haende, Fuesse, Schultern, Brustkorb und Muskelkonturen werden nicht separat
ausgeformt. Die Klassen unterscheiden sich primaer durch Augenfarbe, Waffe und Animation,
nicht durch unterschiedliche Koerpermassen.

### D-083: Waffen-Griffpunkte werden pro Ganzkoerperframe authoriert

Status: Bestaetigt

Jede Pose kann Griffpunkt, Waffenwinkel, Koerperversatz und Vorder-/Hinterkoerper-Ebene
in einem JSON-Profil festlegen. Der Sprite-Player liest diese Metadaten, waehrend die
Waffen weiterhin separate Renderer bleiben. Ein eigener leerer `Weapon Socket` traegt
Rotation und Position; das Waffenbild richtet seinen validierten Griffpunkt an diesem
Socket aus. Fehlende Profile fallen weiterhin sicher auf die prozeduralen Ersatzdaten
zurueck.

### D-084: Root Motion wird getrennt vom Timeline-Endzustand authoriert

Status: Bestaetigt

Jeder Duel-V2-Cue behaelt seine autoritativen Start- und Endpositionen. Ein separates
JSON-Profil beschreibt nur, wie Angreifer und Verteidiger den normierten Weg zwischen
diesen Punkten durchlaufen. Dadurch kann ein Dreifachschlag drei kurze Raumgewinne, ein
schwerer Angriff eine lange Ausholphase und ein Konter einen Vorstoss mit anschliessendem
Rueckstoss zeigen, ohne Positionen oder Kampfregeln neu zu berechnen. Kurven duerfen fuer
rein visuelles Ueberschwingen kurz ausserhalb von null bis eins liegen; Cue-Ende und der
folgende Cue schliessen trotzdem exakt am festgelegten Endzustand an. Fehlende oder
ungueltige Profile verwenden eine sichere Smoothstep-Kurve.

### D-085: Gepaarte Sprite-Posefolgen sind Content statt Player-Sondercode

Status: Bestaetigt

Angreifer- und Zielpose einer Bewegung werden gemeinsam in einem JSON-Profil unter einem
stabilen Motion-Praefix authoriert. Beide Seiten muessen gleich viele Frames besitzen und
nur bekannte Ganzkoerperposen verwenden. Der schwere Angriff ist der erste Nutzer dieses
Vertrags und verwendet sieben synchronisierte Frames fuer Ausholen, Einzelschlag und
Trefferreaktion. Timing, Kontakte, Root Motion und Regelergebnis bleiben weiterhin in ihren
getrennten Vertraegen. Ein ungueltiges oder fehlendes Poseprofil faellt auf die sichere
Standardsequenz des Sprite-Players zurueck.

### D-086: Klassenangriffsposen duerfen pro Charakterklasse variieren

Status: Bestaetigt

Ein gepaartes Sprite-Motion-Profil kann optional auf die Klasse des dargestellten Akteurs
begrenzt werden. Bei gleichem Motion-Praefix gewinnt der klassenspezifische Eintrag gegen
den allgemeinen Fallback. Der Swordsman verwendet fuer seinen Klassenangriff eine
vorwaertsgerichtete Stichfolge; der Dark Mage baut den Angriff ueber Stab- und
Zauberhaltungen auf. Beide konsumieren weiterhin denselben bereits entschiedenen
Combat Beat. Die Auswahl veraendert weder Schaden, Konter, Kontakte noch Initiative.

### D-087: Boss-Phasenwechsel ist ein expliziter Cue der Sprite-Duell-Timeline

Status: Bestaetigt

Ein vorhandener `EncounterPhaseTransition` wird vor dem ersten Kampf-Beat als eigener
rigfreier Timeline-Cue eingefuegt. Eine gepaarte Neun-Frame-Sequenz choreografiert
Boss und Gegner waehrend Fokus, Energieausbruch und Enthuellung. Aura, Augenlicht,
Abdunklung, Kamerazoom und Impulsblitz lesen ausschliesslich Praesentationsdaten; sie
duerfen weder den Encounterzustand noch Lebenspunkte, Initiative oder Regelergebnisse
veraendern. Hauptkampf und Animation Lab konsumieren denselben Cue und dasselbe
Motion-Profil.

### D-088: Die entfesselte Bosskombo ist eine eigene Sprite-Motion-Familie

Status: Bestaetigt

Ein aktiver Bossphasenhinweis wird getrennt vom einmaligen Transformations-Cue an den
Sprite-Player uebergeben. Angriffe von Spieler zwei erhalten dadurch die Motion-IDs
Abgrundsalve, Rissimpuls, Sternenlose Lanze und Weltenfinsternis. Ihre gepaarten
Posefolgen und Root-Motion-Kurven sind Content; der Timeline-Compiler waehlt lediglich
anhand der bereits vorhandenen Combo-Position. Aura, Augenlicht und Finisher-Impuls
bleiben Praesentation. Konter, Blocken, Schaden und Initiative werden weiterhin vor der
Wiedergabe entschieden und koennen durch die Bossfamilie nicht veraendert werden.

### D-089: Karten- und Statuseffekte sind timeline-basierte Welt-Sprites

Status: Bestaetigt

BonusDamage, Critical, Schild, Heilung, Lebensraub, Blutung und Gift werden im aktiven
Sprite-Duell durch einen eigenen gepoolten Welt-Effekt-Renderer dargestellt. Dieser
Renderer konsumiert ausschliesslich unveraenderliche `CombatEffectCue`-Daten und darf
keine Wirkung neu berechnen. Sein Zustand folgt der absoluten Timeline-Zeit. Effekte
duerfen ueber einen Bewegungs-Cue und am Sequenzende kurz auslaufen; dazu wird nur die
Praesentationsdauer verlaengert, nicht die fachliche Kampftimeline.

### D-090: Beinarbeit bleibt Ganzkoerper-Sprite-Content

Status: Bestaetigt

Vorstoesse, Rueckwege und spaetere Kombos erhalten eigene linke und rechte Schrittframes.
Auch diese Frames zeigen jeweils die komplette Figur und fuehren weder Bones noch
separate Gliedmassen wieder ein. Waffen-Griffpunkt, Winkel und Kontaktabstand bleiben
pro Frame authorierbare Metadaten. Dadurch koennen Beine und Waffenkontakt verfeinert
werden, ohne Regelcode, Timeline oder Sprite-Player zu verzweigen.

Der erste umgesetzte Satz besteht aus klassenspezifischen Lead- und Rear-Schrittbildern
fuer Entrance und leichten Dreifachschlag. Ein prozedurales Ganzkoerperbild bleibt nur
Fallback fuer fehlenden Content. Weitere Angriffs- und Rueckwegfamilien erweitern dieselbe
Posebibliothek, statt einen zweiten Bewegungsplayer einzufuehren.

### D-091: Koerperkontakt ist authorierbare Frame-Metadaten

Status: Bestaetigt

Jeder `DuelSpriteFrame` besitzt neben WeaponSocket und Waffenwinkel einen lokalen
Kontaktanker am Koerper. Der Sprite-Akteur spiegelt diesen Punkt mit der Blickrichtung;
Kontakt-VFX werden am aktuellen Anker des Verteidigers dargestellt. Der Anker veraendert
weder Kontaktzeit noch Regelergebnis. Eine spaetere Waffenlaengen- und Spitzenkorrektur
darf denselben Punkt verwenden, bleibt aber ebenfalls reine Praesentation.

### D-092: Spriteframes besitzen authorierbare Zeitgewichte

Status: Bestaetigt

Ein `DuelSpriteClip` zeigt seine Ganzkoerperframes nicht mehr zwingend fuer gleich lange
Zeit. Jede Posefolge darf pro Frame ein positives Gewicht authorieren; der Player bildet
diese Gewichte auf die unveraenderte Cue-Dauer ab. Kontaktmarker, Root-Motion-Endpunkte
und Kampfergebnisse bleiben weiterhin Eigentum der Timeline beziehungsweise der Regeln.

Der leichte Dreifachschlag dient als erste Referenz mit zwoelf Bildplaetzen und drei
gezielt getakteten Kontaktposen. Wiederholte Posen sind zulaessige Entwicklungsplatzhalter,
damit neue Zwischenzeichnungen einzeln ersetzt werden koennen, ohne Player, Cue oder
Testvertrag erneut umzubauen. Ungueltige Gewichte oder eine abweichende Anzahl verwerfen
das Content-Profil und aktivieren die sichere Standardfolge.

### D-093: Klassenidentitaet, Waffenklasse und Build bleiben getrennt

Status: Bestaetigt

Der erste Vertical Slice wird weiterhin nur mit Swordsman und Dark Mage fertiggestellt.
Der geplante Ausbau umfasst Blade Dancer, Lancer, Soul Reaper, Martial Master,
Gladiator und Summoner. Diese Rollen werden von der Lesbarkeit moderner
Stickman-Action-RPGs inspiriert, erhalten aber eigene Namen, Silhouetten, Effekte und
Bewegungsfolgen.

Eine Charakterklasse bestimmt Grundhaltung, Bewegungsfamilie, visuelle Effektsprache
und Klassenangriff. Die Waffenklasse bestimmt kompatible Waffen- und Griffprofile.
Kraft, Krit, Blutung, Gift und Lebensraub bleiben unabhaengige Buildbausteine. Dadurch
entstehen mehrere Builds pro Klasse, ohne Klassenvarianten als Sonderfaelle in den
Kampfresolver einzubauen.

Ultimates sind vorerst nur Konzepte fuer Art und Animation. Sie werden erst als
Regelaktion aufgenommen, wenn Aufladung, Kosten, Angriffstyp, Konterbarkeit,
Slotverbrauch und Replay-Vertrag beschlossen wurden.

### D-094: Der Swordsman verwendet eine klassische schwarze Basissilhouette

Status: Bestaetigt

Der Swordsman wird nicht mehr aus seinem bisherigen authorbaren V2-PNG-Sheet geladen.
Alle Koerperposen entstehen stattdessen deterministisch als vollstaendige Spriteframes
aus einer gemeinsamen klassischen Formensprache: schwarzer runder Kopf, konisch
zulaufender Koerper, kraeftige geradlinige Gliedmassen und kurze abgerundete Fuesse.
Farbige Augen und anatomische Muskelkonturen entfallen. Die Waffe bleibt weiterhin ein
getrenntes Sprite am authorierbaren WeaponSocket.

Die Entscheidung betrifft ausschliesslich den sichtbaren Swordsman-Content. Timeline,
Regeln, Root Motion, Framegewichte, Dark-Mage-Sheet und der rigfreie Sprite-Player bleiben
unveraendert. Spaetere einzigartige Zwischenframes muessen dieselben Proportionen
einhalten.

### D-095: Der aktuelle Figurenprototyp verwendet vorerst keine Stickfigures

Status: Bestaetigt

Die bisherige Stickfigure-Produktion wird pausiert. Fuer die naechste visuelle
Erkundung verwendet das Team vollstaendige 2D-Charaktersprites aus dem vorhandenen
FFBE-Archiv als interne Bewegungs- und Stilreferenz. Ein Entwicklungs-Browser listet
alle erkannten Figuren und Animationen, bereitet eine ausgewaehlte GIF-Sequenz erst
bei Bedarf vor und speichert sie ausserhalb der Unity-Assets im lokalen Cache.

Die Referenzgrafiken sind keine automatisch freigegebenen Release-Assets. Vor einer
Veroeffentlichung muessen sie durch eigene oder nachweislich lizenzierte Figuren
ersetzt werden. Kampfresolver, Kartenregeln und die vorausberechnete Timeline bleiben
vom Figurenwechsel unberuehrt.

### D-096: Sprite-Formen bilden serienbewusste, kuratierbare Figurenklassen

Status: Bestaetigt

Katalogeintraege mit einem eindeutigen gemeinsamen Basisnamen werden innerhalb
derselben Serie zu einer datengetriebenen Figurenklasse zusammengefasst. `Dark Rain`,
`Aldore King Rain` und weitere FFBE-Formen gehoeren dadurch zur Klasse `Rain`. Die
Klasse besitzt einen gemeinsamen Animationspool aus allen zugehoerigen
Sprite-Varianten. Jede auswaehlbare Animation zeigt weiterhin Formname,
Variantennummer und Quell-ID, damit Herkunft, Austausch und spaetere Kuratierung
eindeutig bleiben.

Die automatische Zuordnung bevorzugt einen vollstaendigen Basisnamen am Ende und
danach am Anfang eines Formnamens. Reine Teilwoerter werden nicht akzeptiert.
Kombinationsfiguren mit Trennern wie `Rain & Fina` bleiben eigenstaendig, weil sie
mehrere Figuren darstellen. Seriengrenzen werden standardmaessig nicht ueberschritten,
damit etwa `Adam` und `Adam Jensen` oder `Cloud` und `Cloud of Darkness` nicht allein
wegen ihres Namens verschmelzen.

Serienuebergreifende Varianten werden nur ueber bestaetigte, explizite Zuordnungen
verbunden. Dazu gehoeren derzeit die sieben Monster-Hunter-Kostuemfamilien von Fina,
Jake, Lasswell, Lid, Nichol, Rain und Sakura sowie `Cloud (KH)` und `Sephiroth (KH)`.
Die Regeln bleiben zentral erweiterbar; es entstehen keine fest codierten
C#-Unterklassen pro Figur.

### D-097: Spielidentitaet wird durch einen zentralen Charakterkatalog bestimmt

Die Prototypklassen `Swordsman` und `DarkMage` werden durch 40 stabile Charakter-IDs
ersetzt. Rain und Lasswell uebernehmen fuer alte Speicherstaende die beiden bisherigen
IDs als Migrationsziele. Ein zentraler Katalog verwaltet Anzeigename,
Praesentationsfamilie und Standardwaffe; Regeln, Waffenklassen, Builds und
Charakterdecks bleiben getrennt.

Noch nicht authorierte Figuren verwenden kontrollierte Blade- oder Magic-Fallbacks.
Damit ist jeder Charakter sofort technisch auswaehlbar, ohne vorzugeben, dass bereits
40 vollstaendige Decks oder Animationssaetze fertig sind. FFBE-Sprites bleiben
ausschliesslich interne Referenz- und Prototypassets.

### D-098: Kartenregeln und Dreier-Animationsrezepte bleiben getrennte Kataloge

Rains 20 Karten sind als echte Regeldefinitionen und als separates
Praesentationsmapping umgesetzt. Jede Karte besitzt genau ein Rezept aus exakt drei
Quellclips. Regelwerte und Tags enthalten keine Spritepfade; Animationen enthalten
keine Schadenslogik. Dadurch koennen Framebereiche, Kontaktpunkte oder spaetere eigene
Grafiken ersetzt werden, ohne Kampfregeln und Speicherformat zu veraendern.

Alle 60 Prototypverweise werden gegen den vorhandenen FFBE-Katalog validiert. Das
Rain-Deck ist fuer neue freie Kaempfe und Kampagnenlaeufe aktiv. Nur Dreifachschnitt
und Feuerklinge tragen bereits den Status `PreviewApproved`; die uebrigen Rezepte
bleiben bis zur visuellen Duellabnahme `SourceSelected`.

### D-099: Die Karten-ID ist der stabile Schluessel zwischen Kampf und Animation

Eine ausgespielte Karte traegt ihre Definitions-ID durch `AttackMove` beziehungsweise
`DefenseMove`, Kampfereignisse, Replay-Snapshot, Matcharchiv und Choreografie. Erst der
Duel-V2-Timeline-Compiler loest diese ID gegen den separaten Animationsrezeptkatalog
auf. Der Sprite Player erhaelt dadurch das exakte Dreier-Rezept, ohne Kartenregeln oder
Schadensberechnung zu kennen.

Basisaktionen behalten eine leere Karten-ID und verwenden die allgemeinen
Animationen. Die neuen Archivfelder sind optional, damit alte Spielstaende und Replays
weiter geladen werden koennen. Solange die FFBE-Quellframes noch nicht im mobilen
Spritepfad liegen, dient eine explizite Zuordnung der Quellschluessel zu vorhandenen
Ganzkoerper-Posen als visueller Fallback; sie ist keine neue Regelquelle.

### D-100: Nur visuell freigegebene Rezepte gelangen in mobile Spriteatlanten

Der Authoring-Export liest Kartenrezepte und packt nur Clips mit dem Status
`PreviewApproved` in hoechstens 4096 mal 4096 Pixel grosse Atlas-Seiten. Der mobile
Duel-V2-Player laedt diese Seiten ueber Unity-Ressourcen, erzeugt daraus vollständige
Spriteframes und behaelt die relativen GIF-Framezeiten bei. Python und das 2,7-GB-
Quellarchiv sind keine Laufzeitabhaengigkeiten.

`SourceSelected`-Rezepte verwenden weiterhin den vorhandenen Ganzkoerper-Fallback,
selbst wenn einzelne ihrer Quellclips wegen einer anderen Karte bereits exportiert
sind. So ist der Freigabestatus eine echte Qualitaetsschranke. Dreifachschnitt und
Feuerklinge benoetigen derzeit fuenf Atlas-Seiten mit rund 7,8 MiB unkomprimiertem
RGBA-Umfang. Ein Export aller ungeprueften Rain-Rezepte haette dagegen bis zu rund
592 MiB Texturspeicher erreichen koennen und wird deshalb nicht ausgeliefert.

## Offen

### O-003: Nicht erreichte Karten

Vorlaeufige Annahme: Nicht aufgedeckte Karten kehren auf die Hand zurueck.

