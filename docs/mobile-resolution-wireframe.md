# Mobile Kampfaufloesung

## Ziel

Die Kampfaufloesung zeigt die bereits vollstaendig berechnete Runde als eine
kontinuierliche Stickfigure-Sequenz. Sie ist keine schrittweise Regelausgabe und wartet
nicht nach jedem Vergleich auf eine Eingabe. Trefferketten, Konter und
Initiativewechsel sollen wie ein zusammenhaengender Kampf wirken.

Referenz ist weiterhin ein Smartphone im 16:9-Querformat ab 1280 x 720 innerhalb der
vorhandenen Safe Area.

## Informationshierarchie

Waehrend eines normalen aktiven Beats bleibt die Kampfbuehne frei von permanenten
HUD-Elementen. Figuren, Waffen, Kamera, Augenblitz, Trefferreaktionen, VFX und Audio
tragen die eigentliche Erklaerung.

Nur ereignisbezogen und kurz sichtbar:

1. Lebenspunkte, wenn sich ein Wert aendert
2. kompakte Schadens- oder Heilungszahl am betroffenen Ziel
3. Statussymbol, wenn Blutung, Gift oder Schild veraendert wird
4. optionaler Initiativehinweis, falls Augenblitz und Bewegungswechsel allein nicht
   eindeutig genug sind

Vor Sequenzbeginn und nach Rundenende duerfen Namen, Lebenspunkte und Rundenergebnis
kurz vollstaendig erscheinen. Pause und Tempo werden erst nach einer Beruehrung als
Overlay eingeblendet und verschwinden wieder ohne Eingabe.

Nicht auf der Kampfbuehne sichtbar:

- die zehn Planungsfelder
- die vollstaendige Hand
- lange Waffen- oder Kartenerklaerungen
- ein dauerhaftes Textprotokoll
- Kampagnensteuerung

## Variante Kino

Bestaetigte Hauptansicht fuer normale Kaempfe:

- Figuren und Animation erhalten die gesamte Kampfflaeche.
- Es gibt waehrend der laufenden Aktion keine permanenten Lebenspunkte, Rundentexte,
  Kartenvergleiche, Combozaehler oder Steuerbuttons.
- Lebenspunkte pulsieren nur nach einer echten Aenderung kurz an den oberen Raendern.
- Schaden, Heilung und neue Statuswerte erscheinen direkt am betroffenen Ziel und
  verschwinden innerhalb der laufenden Reaktion wieder.
- Beim Konter leuchtet das Auge der konternden Figur auf; danach wechselt die
  Choreografie ohne Lade- oder Bestaetigungspause zum neuen Angreifer.
- Eine Beruehrung der Kampfflaeche blendet Pause, Tempo und bei Bedarf Ueberspringen
  als temporaeres Overlay ein.

Diese Variante ist die Produktionsrichtung. Detailerklaerungen gehoeren in Planung,
Replay und Animation Lab, nicht dauerhaft ueber die Kampfanimation.

## Variante Taktisch

Alternative fuer Animation Lab, Replay und spaetere Barrierefreiheitsoptionen:

- Angriff und Verteidigung bleiben als groessere Vergleichskarten sichtbar.
- Eine kompakte Ereignisleiste zeigt vergangene und folgende Beats der Sequenz.
- Ergebnis und Schadensherkunft sind leichter zu analysieren.
- Die Figuren erhalten weniger Bildschirmflaeche; deshalb ist diese Variante nicht die
  empfohlene Standardansicht fuer normale Kaempfe.

## Ablauf eines sichtbaren Beats

1. Die Figuren beginnen ohne zusaetzliche Texttafel mit Antizipation und Bewegung.
2. Kontakt, Parade, Block oder Ausweichen werden am echten Animationszeitpunkt gezeigt.
3. Ergebnis, Schaden und Effekte werden durch Bewegung, VFX, Audio und einen kurzen
   Informationsimpuls synchron sichtbar.
4. Bei einem Treffer setzt dieselbe Seite ihre Kette fort.
5. Bei einem Konter markiert der Augenblitz den Wechsel; der neue Angreifer uebernimmt
   aus seiner aktuellen Buehnenposition.
6. Erst nach dem letzten Beat folgen Rundenend-Statusschaden und Abschlussbanner.

Die konkreten Zeitfenster fuer Engagement, Antizipation, Treffer, Hit Stop, Kontakt,
Reaktion, Erholung und Settle liegen im datengetriebenen Timingvertrag. Das temporaere
Steuerungs-Overlay verwendet unabhaengig davon unskalierte Echtzeit: Es verschwindet
nach 2,5 Sekunden ohne Eingabe, bleibt waehrend einer Pause aber erreichbar.

## Abnahmekriterien

- Die Kampfbuehne besitzt bei 1280 x 720 waehrend eines normalen Beats keine
  permanent sichtbaren HUD-Panels.
- Lebenspunkte erscheinen nur bei Sequenzstart, Wertaenderung und Rundenende.
- Kein normaler Beat benoetigt eine Bestaetigung oder feste Zwe Sekunden Wartezeit.
- Trefferketten wirken kontinuierlich und verwenden bei Bedarf Opener, Folgeangriff
  und Finisher.
- Ein Konter ist primaer durch Augenblitz, Kontaktreaktion und sichtbaren
  Initiativewechsel eindeutig; Text ist nur ein optionaler Barrierefreiheitshinweis.
- Pause und Tempo bleiben per Beruehrung erreichbar, sind aber nicht permanent sichtbar.
- Die eingeblendeten Pause- und Tempo-Touchziele sind bei 1280 x 720 mindestens
  48 Bildschirm-Pixel hoch; ihre Beschriftung erreicht mindestens 14 Bildschirm-Pixel.
- Steuerungsflaeche und Panel bleiben auch bei seitlichen sowie oberen Safe-Area-
  Einzuegen vollstaendig innerhalb der sicheren Flaeche.
- Reduzierte Bewegung kann spaeter dieselben Beats mit kuerzeren Bewegungswegen und
  unveraenderter Regelerklaerung darstellen.
