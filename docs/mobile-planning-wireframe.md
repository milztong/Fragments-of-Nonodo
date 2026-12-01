# Mobiler Planungsbildschirm

## Zielgeraet

- primaere Kampfansicht: Querformat 16:9
- kleinste Referenz fuer die erste Greybox: 1280 x 720
- alle wesentlichen Aktionen bleiben innerhalb der Safe Area
- Zielgroesse interaktiver Flaechen: mindestens 44 x 44 physische Pixel

## Informationshierarchie

1. Gegner- und Spielerlebenspunkte sowie Runde bleiben permanent sichtbar.
2. Die zehn eigenen Planungsfelder bilden den Mittelpunkt der Planung.
3. Eine ausgewaehlte Aktion wird anschliessend einem Feld zugewiesen.
4. Handkarten und Basisaktionen teilen dieselbe Auswahlzone.
5. Der Bestaetigungsbereich zeigt vor der Freigabe die belegten Felder als `x / 10`.
6. Die grosse Kampfbuehne ist waehrend der Planung ausgeblendet und erscheint erst
   bei der Aufloesung der vollstaendigen Sequenz.

## Varianten

### Fokus

Angriff und Abwehr verwenden eine gemeinsame, umschaltbare Auswahlzone. Dadurch
bleiben Karten und Touchziele auf kleinen Displays breit genug. Diese Variante ist
die empfohlene Basis fuer die Unity-Greybox.

### Geteilt

Angriffs- und Abwehroptionen bleiben gleichzeitig links und rechts sichtbar. Der
Wechsel zwischen beiden Kategorien entfaellt, aber Handkarten und Feldtexte erhalten
weniger Platz. Diese Variante eignet sich eher fuer Tablets oder sehr breite Displays.

## Abnahmekriterien

- Kein Pflichttext und keine Pflichtaktion wird bei 1280 x 720 abgeschnitten.
- Alle zehn Felder sind gleichzeitig sichtbar und eindeutig nummeriert.
- Angriff und Abwehr sind neben Farbe auch durch Text bezeichnet.
- Ein leerer, belegter und aktuell ausgewaehlter Slot sind unterscheidbar.
- `PLAN PRUEFEN` bleibt erreichbar, ohne horizontal oder vertikal zu scrollen.
- Nur die Karten- beziehungsweise Aktionsauswahl darf horizontal scrollen.
