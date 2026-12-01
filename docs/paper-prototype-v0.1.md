# Papierprototyp v0.1

## Testzweck

Version 0.1 testet nur die Kernmechanik:

- vier unabhaengige Positionszeiger
- Treffer behaelt Initiative
- Konter wechselt Initiative
- Fortsetzung an der richtigen Position
- Verhalten bei Angriffsfeld 5
- grundlegende Karten- und Schadensverwaltung

Klassenbalance, Deckbau, komplexe Karteneffekte und Matchdauer sind ausdruecklich
nicht Teil dieses Tests.

## Spieler

### Swordsman

- 100 Lebenspunkte
- Basisangriffe verursachen 1 Schaden
- Klassenangriff: Sword Technique
- verwendet das Swordsman-Testdeck

### Dark Mage

- 100 Lebenspunkte
- Basisangriffe verursachen 1 Schaden
- Klassenangriff: Dark Spell
- verwendet das Dark-Mage-Testdeck

Beide Klassen sind mechanisch identisch.

## Kostenlose Basisaktionen

### Angriff

| Aktion | Typ | Schaden |
|---|---|---:|
| Leichter Angriff | Light | 1 |
| Schwerer Angriff | Heavy | 1 |
| Klassenangriff | Class | 1 |

### Verteidigung

| Aktion | Kontert |
|---|---|
| Parieren | Light |
| Blocken | Heavy |
| Ausweichen | Class |

Eine nicht passende Verteidigung verhindert in v0.1 keinen Schaden und besitzt
keinen weiteren Effekt.

## Standard-Testkarten

Jede Karte besitzt ausschliesslich einen Angriffstyp und 2 Schaden. Es gibt keine
Trigger, Statuswerte, Zusatzkosten oder Sonderregeln.

### Swordsman-Testdeck: 20 Karten

| Anzahl | Kartenname | Typ | Schaden |
|---:|---|---|---:|
| 7 | Precise Slash | Light | 2 |
| 7 | Crushing Slash | Heavy | 2 |
| 6 | Sword Technique | Class | 2 |

### Dark-Mage-Testdeck: 20 Karten

| Anzahl | Kartenname | Typ | Schaden |
|---:|---|---|---:|
| 7 | Shadow Spark | Light | 2 |
| 7 | Crushing Hex | Heavy | 2 |
| 6 | Dark Spell | Class | 2 |

Die unterschiedlichen Namen haben keine mechanische Bedeutung.

## Vorbereitung

1. Jeder Spieler waehlt eine der beiden Klassen.
2. Beide setzen ihre Lebenspunkte auf 100.
3. Beide mischen ihr Testdeck und ziehen fuenf Karten.
4. Ein Muenzwurf bestimmt den ersten Angreifer der ersten Runde.
5. Beide erhalten je fuenf nummerierte Angriffs- und Verteidigungsfelder.
6. Alle vier Positionszeiger beginnen auf Position 1.

## Planung

Jedes der zehn Felder wird verdeckt belegt:

- Angriffsfelder: Basisangriff oder Standard-Angriffskarte
- Verteidigungsfelder: Parieren, Blocken oder Ausweichen

Eine Handkarte darf nur einmal eingesetzt werden. Fuer v0.1 existieren noch keine
Verteidigungskarten.

## Aufloesung

1. Angriff und zugehoerige Verteidigung werden aufgedeckt.
2. Stimmt die Verteidigung mit dem Kontertyp ueberein, entsteht kein Schaden.
3. Bei einem Konter werden beide beteiligten Zeiger weitergesetzt und die
   Initiative wechselt.
4. Ohne Konter wird der Angriffsschaden abgezogen. Beide beteiligten Zeiger werden
   weitergesetzt und der Angreifer behaelt die Initiative.
5. Der neue aktive Angreifer verwendet immer seinen eigenen aktuellen
   Angriffszeiger.

## Angriffsfeld 5

- Angriff 5 und die zugehoerige Verteidigung werden normal aufgeloest.
- Wird Angriff 5 nicht gekontert, endet die Runde.
- Wird Angriff 5 gekontert, wechselt die Initiative und der Gegner setzt seine
  eigene Angriffskette fort.
- Erhaelt der Spieler mit bereits erschoepfter Angriffsreihe spaeter erneut die
  Initiative, endet die Runde sofort.

## Rundenende

- Aufgeloeste Karten kommen auf den Ablagestapel.
- Nicht aufgedeckte Karten kehren vorlaeufig auf die Hand zurueck.
- Beide Seiten ziehen zwei Karten. Reicht der Nachziehstapel nicht aus, werden seine
  Restkarten zuerst gezogen, danach wird der Friedhof gemischt und der Zug fortgesetzt.
- Die Hand darf hoechstens acht Karten enthalten. Sobald sie voll ist, endet der
  Kartenzug und nicht gezogene Karten bleiben oben auf dem Nachziehstapel.
- Sind sowohl Nachziehstapel als auch Friedhof leer, werden nur die noch verfuegbaren
  Karten gezogen; es gibt keinen Erschoepfungsschaden.
- Die vier Positionszeiger werden fuer die neue Runde auf Position 1 gesetzt.
- Die Startinitiative wechselt in jeder neuen Runde automatisch zum anderen Spieler.
- Die am Ende der vorherigen Runde aktive Initiative wird dafuer nicht verwendet.

## Empfohlene Testlaenge

Wegen der bewusst hohen Lebenspunkte und niedrigen Schadenswerte muessen erste
Regeltests nicht bis zum Tod einer Figur gespielt werden. Eine Testsitzung kann
nach fuenf Runden enden. Entscheidend ist die fehlerfreie Aufloesung, nicht der
Gewinner.

## Abbruchkriterien fuer einen Test

Der Durchlauf wird angehalten und protokolliert, wenn:

- nicht eindeutig ist, welcher Zeiger als naechstes verwendet wird
- zwei Regeln zu unterschiedlichen Ergebnissen fuehren
- eine bereits verwendete Karte erneut benutzt werden muesste
- ein Spieler Initiative erhaelt, aber keinen Angriff mehr besitzt
- die Runde weder fortgesetzt noch eindeutig beendet werden kann
