# Spielvision und Kernregeln

## Kurzbeschreibung

Ein mobiles, rundenbasiertes Karten-Kampfspiel. Beide Seiten planen verdeckt je
fuenf Angriffe und fuenf Verteidigungen. Treffer erhalten die Initiative; ein
passender Konter uebergibt sie an den Verteidiger. Eine Roguelike-Kampagne erzeugt
wechselnde Begegnungen, Geschichten und Waffen.

## Designziele

1. Planung soll wichtiger sein als schnelle Reaktion.
2. Ein Konter soll sich wie ein sichtbarer Wendepunkt anfuehlen.
3. Jede Aktion muss nachtraeglich vollstaendig erklaerbar sein.
4. Animationen sollen spektakulaer sein, ohne die Regeln zu beeinflussen.
5. Generierte Inhalte duerfen die Spielbalance nicht umgehen.
6. Ein Run soll auch ohne erreichbaren KI-Dienst fortgesetzt werden koennen.

## Matchzustand

Jeder Spieler besitzt:

- Lebenspunkte
- Nachziehstapel, Hand und Ablagestapel
- fuenf Angriffspositionen
- fuenf Verteidigungspositionen
- einen Angriffszeiger
- einen Verteidigungszeiger
- eine Klasse und eine ausgeruestete Waffe
- aktive Statuseffekte

Damit existieren insgesamt vier unabhaengige Positionszeiger.

## Basisaktionen

Beide Spieler starten mit 100 Lebenspunkten. Jede kostenlose Basisattacke verursacht
im ersten Prototyp genau 1 Schaden, sofern sie nicht gekontert wird.

### Angriff

- Leichter Angriff
- Schwerer Angriff
- Klassenangriff

### Verteidigung

- Parieren kontert den leichten Angriff.
- Blocken kontert den schweren Angriff.
- Ausweichen kontert den Klassenangriff.

Im ersten Regeltest haben falsche Verteidigungen keinen zusaetzlichen Effekt.
Spaetere Teilblock- oder Bonusregeln werden erst nach den Basistests bewertet.

## Rundenablauf

1. In Runde 1 ziehen beide Seiten fuenf Karten.
2. Ab Runde 2 ziehen beide Seiten zwei Karten.
3. Beide Seiten fuellen gleichzeitig und verdeckt alle Angriffs- und
   Verteidigungsfelder.
4. Ein Feld enthaelt eine kostenlose Basisaktion oder eine passende Handkarte.
5. Beide Seiten bestaetigen ihren Plan.
6. Der aktive Angreifer deckt seine naechste Angriffsposition auf.
7. Der Verteidiger deckt seine naechste Verteidigungsposition auf.
8. Angriff, Verteidigung und Karteneffekte werden deterministisch aufgeloest.
9. Der Angriffszeiger des Angreifers und der Verteidigungszeiger des Verteidigers
   werden weitergesetzt.
10. Bei einem Treffer behaelt der Angreifer die Initiative.
11. Bei einem Konter wechselt die Initiative. Der neue Angreifer verwendet seinen
    eigenen aktuellen Angriffszeiger und der neue Verteidiger seinen eigenen
    aktuellen Verteidigungszeiger.
12. Nach dem Rundenende werden abgearbeitete Karten abgelegt und Rundenendeffekte
    ausgefuehrt.
13. Ab Runde 2 wechselt die Startinitiative automatisch zum jeweils anderen Spieler.
    Die Initiative am Ende der vorherigen Runde hat darauf keinen Einfluss.

## Beispiel fuer getrennte Zeiger

Spieler 1 greift mit Position 3 an. Spieler 2 verteidigt mit Position 3 und
kontert. Danach gilt:

- Spieler 1 naechster Angriff: Position 4
- Spieler 2 naechste Verteidigung: Position 4
- Spieler 2 erster Angriff: Position 1
- Spieler 1 erste Verteidigung: Position 1
- Initiative: Spieler 2

## Vorlaeufige Kartenregeln fuer den Papierprototyp

- 20 Karten pro Deck
- fuenf Startkarten
- zwei Karten pro neuer Runde
- Handlimit von acht Karten
- ein Kartenzug endet am Handlimit; ueberzaehlige Karten bleiben in unveraenderter
  Reihenfolge oben auf dem Nachziehstapel
- keine zusaetzliche Manaressource im ersten Test
- Karten duerfen nur in passenden Feldtypen liegen
- eine Karteninstanz darf nur einmal platziert werden
- aufgeloeste Karten kommen auf den Ablagestapel
- reicht der Nachziehstapel nicht aus, werden zuerst seine Restkarten gezogen;
  danach wird der Friedhof gemischt und der Kartenzug fortgesetzt
- sind Nachziehstapel und Friedhof leer, werden nur die verfuegbaren Karten gezogen
- nicht erreichte, nicht aufgedeckte Karten kehren vorlaeufig auf die Hand zurueck
- eine Standard-Angriffskarte verursacht 2 Schaden
- der Effekt-Testpool enthaelt Direktschaden, Zusatzschaden, Heilung, Lebensraub
  und Schild
- Angriffskarten duerfen nur in Angriffsfelder, Verteidigungskarten nur in
  Verteidigungsfelder gelegt werden
- eine Schildkarte besitzt weiterhin einen normalen Verteidigungstyp
- kontert dieser Verteidigungstyp den Angriff, wechselt die Initiative und der
  Schild-Effekt wird nicht ausgeloest
- andernfalls blockiert der Schild die gesamte aktuelle Angriffsaktion inklusive
  aller Treffer und Statuseffekte; die Initiative bleibt beim Angreifer
- die Schildkarte wird nach diesem einen Vergleich abgelegt und wirkt nicht auf
  weitere Angriffe

## Charaktere

Der spielbare Katalog besteht aus 40 stabil identifizierten Charakteren. Die Figur
bestimmt ihr Deck und ihre sichtbaren Animationsrezepte; Waffenklasse und Build bleiben
davon getrennt. Bis ein Charakter eigene kuratierte Animationen besitzt, verwendet er
ein kontrolliertes Blade- oder Magic-Fallbackprofil. Der aktuelle Regeltest bewertet
noch keine Charakterbalance.

Rain und Lasswell werden zuerst als vollstaendige charakterbezogene Decks authoriert.
Eine Karte kombiniert hoechstens drei Angriffsclips; Trefferreaktionen des Gegners
werden separat synchronisiert. Weitere Charaktere koennen danach datengetrieben eigene
Decks erhalten, ohne neue Kampfregel-Unterklassen einzufuehren.

Ein Ultimate ist noch keine Regelaktion des aktuellen Prototyps. Vor seiner Umsetzung
muessen Aufladung, Kosten, Konterbarkeit, Slotverbrauch und Replay-Ereignisse verbindlich
festgelegt werden. Bis dahin ist die Spalte nur eine Art- und Animationsrichtung.

## Vorlaeufige Waffenklassen

1. Einhandschwert
2. Zweihandwaffe
3. Speer oder Stab

Die Waffenklasse bestimmt das Animationsset. Das individuelle Waffenbild ist
kosmetisch und darf keine frei generierten Spielwerte besitzen.

### Waffenmechaniken v0.1

Waffenmechaniken werden aus festen Effektbausteinen zusammengesetzt. Generative KI
darf Name, Beschreibung und Bild gestalten, aber weder Zahlenwerte noch ausfuehrbare
Effekte erzeugen.

- Gewoehnlich besitzt ein Build-Budget von 1, Selten 2, Episch 3 und Legendaer 4.
- Jede Waffe besitzt genau einen stabilen Build: Kraft, Krit, Blutung, Gift oder
  Lebensraub. Die Waffenklasse liefert unabhaengig davon ihre Signaturwirkung.
- Kraft gibt pro Budgetpunkt +1 Schaden bei jedem erfolgreichen Angriff.
- Krit verursacht bei jedem dritten erfolgreichen Treffer +2 Schaden pro Budgetpunkt.
  Der Zaehler ist absichtlich deterministisch und bleibt ueber Runden erhalten.
- Blutung erhaelt pro Treffer einen Stapel je Budgetpunkt. Am Rundenende verursacht
  sie Schaden in Hoehe aller Stapel und verfaellt danach vollstaendig.
- Gift erhaelt pro Treffer einen Stapel je Budgetpunkt. Am Rundenende verursacht es
  Schaden in Hoehe aller Stapel und verliert danach nur einen Stapel.
- Lebensraub heilt bei jedem erfolgreichen Treffer 25 Prozent des tatsaechlichen
  Trefferschadens pro Budgetpunkt, maximal 100 Prozent.
- Einhandschwerter verursachen bei leichten Angriffen +1 Praezisionsschaden.
- Grossschwerter verursachen bei schweren Angriffen +1 Wuchtschaden.
- Staebe erhalten bei erfolgreichen Klassenangriffen 100 Prozent Lebensraub.
- Konter und Schild verhindern die gesamte Waffenwirkung der betroffenen Attacke.
- Schaden und Heilung werden durch eigene Waffeneffekt-Ereignisse im Replay erklaert.

Die Effektfamilien Zusatzschaden, Krit, Blutung, Gift, Lebensraub und direkte Heilung
sind allgemein wiederverwendbar. Weitere Affixe wie Combo, Exekution,
Ruestungsbruch oder Konterfokus werden spaeter als weitere typisierte Bausteine
ergaenzt. Sie duerfen nicht als einzelne Waffen-Sonderfaelle in den Kampfresolver
eingebaut werden.

## Konter gegen Angriff 5

Verbindliche Regel:

- Angriff 5 wird als verwendet markiert.
- Bei einem Konter wechselt trotzdem die Initiative.
- Der Gegner darf seine verbleibende Angriffskette fortsetzen.
- Erhaelt ein Spieler ohne verbleibenden Angriff spaeter erneut die Initiative,
  endet die Runde.

## Reihenfolge der Kampf- und Karteneffekte

Jede Aktion wird immer in derselben Reihenfolge aufgeloest:

1. Angriffstyp aendern
2. Verteidigungstyp aendern
3. Konter verhindern
4. Konter pruefen
5. Initiative wechseln
6. Ruestung brechen
7. Schild anwenden
8. Direktschaden
9. Zusatzschaden
10. Lebensraub
11. Reflexionsschaden
12. Selbstschaden
13. Status anwenden oder entfernen
14. Heilung
15. Tod pruefen
16. aufgedeckte Karte ablegen
17. Karten ziehen
18. Runde beenden

Mehrere Effekte derselben Stufe werden von links nach rechts in Kartenreihenfolge
ausgefuehrt. Im aktuellen Prototyp sind Schild, Direktschaden, Zusatzschaden,
Lebensraub und Heilung aktiv. Heilung endet bei 100 LP. Lebensraub heilt prozentual
vom tatsaechlich verursachten Schaden; die aktuelle Testkarte verwendet 100 Prozent.

Sterben beide Figuren innerhalb derselben vollstaendig aufgeloesten Aktion, endet das
Match unentschieden. In der Roguelike-Kampagne wird dieses Ergebnis wie eine Niederlage
behandelt, damit daraus kein Fortschritt entsteht.

## Weitere offene Punkte

- Mulligan zu Matchbeginn
- Anzahl erlaubter Kartenkopien
- Planungstimer
- Wirkung nicht passender Verteidigungen

## Ziel der ersten Tests

Balance, Matchdauer und Siegquote werden in v0.1 bewusst noch nicht bewertet. Die
ersten Tests pruefen ausschliesslich:

- Sind alle vier Positionszeiger jederzeit nachvollziehbar?
- Wechselt die Initiative bei jedem Konter korrekt?
- Wird nach einem erneuten Konter an den korrekten Positionen fortgesetzt?
- Funktioniert die Regel bei einem Konter gegen Angriff 5?
- Werden Schaden, Hand, Ablage und nicht erreichte Karten korrekt verwaltet?
