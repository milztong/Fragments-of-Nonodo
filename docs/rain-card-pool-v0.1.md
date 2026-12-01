# Rain-Kartenpool v0.1

## Ziel

Rain bleibt eine zusammengefuehrte Charakterfamilie. Seine zwoelf Formen und 34
Sprite-Varianten liefern das Ausgangsmaterial fuer charakterbezogene Karten. Eine
Karte kombiniert Regelwirkung, Tags und eine aus vorhandenen Animationen gebaute
Aktionssequenz.

Dieser erste Pool enthaelt 20 unterschiedliche Karten:

- 6 leichte Angriffe
- 4 schwere Angriffe
- 4 Klassenangriffe
- 2 Paraden
- 2 Blocks
- 2 Ausweichaktionen

Jede Karte kombiniert genau drei Animationsclips. Ein Clip darf auf den passenden
Framebereich seiner Quellanimation gekuerzt werden. Die Quellvarianten sind
inzwischen fest im Contentkatalog ausgewaehlt und automatisch gegen das vorhandene
Spritearchiv validiert. Framebereiche, Treffermomente und Abspielgeschwindigkeiten
bleiben pro Karte Gegenstand der visuellen Abnahme.

## Leichte Angriffe

| ID | Karte | Form | Animationsrezept | Wirkung | Tags |
| --- | --- | --- | --- | --- | --- |
| `rain.light.triple-cut` | Dreifachschnitt | Rain | `2move -> 3atk -> 3atk` | 2 Schaden + 1 Zusatzschaden | `precision`, `multi-hit` |
| `rain.light.forward-slash` | Vorwaertsschnitt | Rain | `standby -> 2move -> 3atk` | 2 Schaden | `precision` |
| `rain.light.hunter-flurry` | Jaegerwirbel | Hunter Rain | `2move -> 3atk -> jump` | 2 Schaden + 1 Zusatzschaden | `multi-hit` |
| `rain.light.chocobo-rush` | Chocobo-Ansturm | Chocobo Rain | `standby -> 2move -> 3atk` | 2 Schaden | `forceful` |
| `rain.light.vagrant-feint` | Wandererfinte | Vagrant Knight Rain | `standby -> 2move -> 3atk` | 2 Schaden | `precision` |
| `rain.light.crimson-siphon` | Blutroter Schnitt | Dark Rain | `2move -> 3atk -> magicatk` | 2 Schaden, 100 Prozent Lebensraub | `vampiric` |

## Schwere Angriffe

| ID | Karte | Form | Animationsrezept | Wirkung | Tags |
| --- | --- | --- | --- | --- | --- |
| `rain.heavy.royal-breaker` | Koeniglicher Brecher | Aldore King Rain | `jump -> 3atk -> atk1` | 3 Schaden | `forceful` |
| `rain.heavy.demon-cleaver` | Daemonenspalter | Demon Rain | `jump -> 3atk -> magicatk` | 2 Schaden + 2 Zusatzschaden | `forceful` |
| `rain.heavy.inferno-crash` | Inferno-Einschlag | Infernal Fire Rain | `limitmove -> 3atk -> super` | 3 Schaden + 1 Zusatzschaden | `forceful` |
| `rain.heavy.awakened-descent` | Erwachter Niederschlag | Awakened Rain | `jump -> 3atk -> limitatk` | 2 Schaden + 1 Zusatzschaden | `forceful`, `multi-hit` |

## Klassenangriffe

| ID | Karte | Form | Animationsrezept | Wirkung | Tags |
| --- | --- | --- | --- | --- | --- |
| `rain.class.fire-blade` | Feuerklinge | Rain | `magic -> magicatk -> limitatk` | 2 Schaden + 1 Zusatzschaden | `forceful` |
| `rain.class.dark-nova` | Dunkle Nova | Dark Rain | `magic -> magicatk -> super` | 2 Schaden, 100 Prozent Lebensraub | `vampiric` |
| `rain.class.warriors-prayer` | Gebet des Kriegers | Rain -Warrior's Prayer- | `magic -> magicatk -> limitatk` | 1 Schaden und 3 Heilung | `recovery` |
| `rain.class.neo-vision-burst` | Neo-Vision-Burst | Rain -Neo Vision- | `brave -> limitatk -> super` | 2 Schaden + 2 Zusatzschaden | `precision`, `multi-hit` |

## Verteidigung

Jede Karte besitzt den bestehenden Ein-Treffer-Schild. Trifft ihr Verteidigungstyp
den passenden Angriff, wird normal gekontert und der Schild nicht verbraucht. Bei
einem falschen Verteidigungstyp verhindert der Schild genau diese eine Angriffsaktion,
ohne die Initiative zu wechseln.

| ID | Karte | Typ | Form | Animationsrezept | Wirkung |
| --- | --- | --- | --- | --- | --- |
| `rain.defense.parry.flame` | Flammenparade | Parieren | Infernal Fire Rain | `2move -> standby -> 1idle` | Schild 1 |
| `rain.defense.parry.demon` | Daemonenparade | Parieren | Demon Rain | `jump -> standby -> 1idle` | Schild 1 |
| `rain.defense.block.royal` | Koenigswache | Blocken | Aldore King Rain | `standby -> magic -> 1idle` | Schild 1 |
| `rain.defense.block.awakened` | Erwachte Barriere | Blocken | Awakened Rain | `magic -> standby -> 1idle` | Schild 1 |
| `rain.defense.dodge.shadow-step` | Schattenschritt | Ausweichen | Dark Rain | `jump -> limitmove -> standby` | Schild 1 |
| `rain.defense.dodge.hunter-escape` | Jaegerrolle | Ausweichen | Hunter Rain | `jump -> 2move -> standby` | Schild 1 |

## Produktionsregeln

1. Eine normale Kartenanimation wechselt nicht zwischen sichtbar verschiedenen
   Rain-Formen.
2. Ein Formenwechsel ist nur als ausdrueckliche Transformationskarte erlaubt.
3. Mehrere visuelle Treffer muessen nicht automatisch mehrere Regeltreffer bedeuten.
   Die Regelwirkung bleibt allein in der Kartendefinition.
4. Karten-Tags aktivieren Waffen-Builds, veraendern aber nicht die Animationsdatei.
5. Jede Sequenz braucht Eintritt, Treffermoment, Reaktion des Gegners und einen
   fliessenden Uebergang zur folgenden Aktion.
6. Die FFBE-Dateien bleiben interne Referenz- und Prototyp-Assets. Fuer eine
   Veroeffentlichung werden eigene oder rechtmaessig lizenzierte Grafiken benoetigt.
7. Jede Karte besteht aus genau drei Animationsclips. Zusaetzliche Quellanimationen
   sind auch fuer Ultimates nicht erlaubt; komplexere Bewegungen werden durch
   Frameauswahl innerhalb dieser drei Clips gebaut.

## Naechste Abnahme

Im Sprite-Browser werden zuerst die sechs leichten Angriffe verglichen. Fuer jede
Karte werden konkrete Varianten-ID, Framebereich, Treffermoment und gewuenschte
Abspielgeschwindigkeit festgehalten. Danach folgen schwere Angriffe,
Klassenangriffe und Verteidigungen.

## Implementierungsstand

- Alle 20 Karten sind als Regelinhalt in `prototype-content.json` vorhanden.
- Das aktive Rain-Deck enthaelt jede Karte genau einmal: 14 Angriffe und 6
  Verteidigungen.
- Alle 20 Animationsrezepte besitzen exakt drei Clips; alle 60 Verweise auf Einheit,
  Form und Animationsschluessel wurden gegen den FFBE-Katalog geprueft.
- Basis-Rain verwendet fuer die bestaetigten Sequenzen die Quelle `100000102`.
- Hunter Rain verwendet `100000116`, Chocobo Rain `100021306`, Vagrant Knight Rain
  `100015006`, Dark Rain `100037807`, Aldore King Rain `100023207`, Demon Rain
  `401000207`, Infernal Fire Rain `100027127`, Awakened Rain `100015807` und
  Warrior's Prayer Rain `100039317`.
- Neo-Vision-Burst kombiniert innerhalb derselben Form `brave` aus `100031017` mit
  `limitatk` und `super` aus `100031007`, da keine einzelne vorhandene Variante alle
  drei benoetigten Clips enthaelt.
- Die Karten-ID bleibt beim Aufdecken, im Replay und in der Choreografie erhalten.
  Duel V2 loest sie gegen den separaten Rezeptkatalog auf und uebergibt das gefundene
  Dreier-Rezept an den Sprite Player.
- Alte Replays ohne Karten-ID bleiben lesbar. Basisaktionen besitzen absichtlich kein
  Kartenrezept und verwenden weiterhin die allgemeine Angriffsanimation.
- Der mobile Sprite Player spielt fuer `PreviewApproved`-Rezepte die drei gepackten
  FFBE-Quellclips direkt und mit ihren relativen Framezeiten ab. Dreifachschnitt
  besteht dadurch aus 34 Originalframes (`2move`: 4, zweimal `3atk`: je 15).
- Feuerklinge und Dreifachschnitt benoetigen zusammen nur fuenf Atlas-Seiten. Die
  Quelldateien sind etwa 0,2 MiB gross und belegen unkomprimiert rund 7,8 MiB, statt
  alle 18 noch ungeprueften Rezepte vorsorglich in den Build zu laden.
- `SourceSelected` bleibt bewusst auf dem Ganzkoerper-Fallback. Erst die visuelle
  Abnahme aendert den Status und nimmt die benoetigten Quellclips in den Atlasexport
  auf; Regeln und Replayformat bleiben davon unberuehrt.

## Bestaetigte Referenzsequenz

`Rain - Feuerklinge` ist als erste Kartenchoreografie visuell bestaetigt. Die
Referenz liegt unter
`art/previews/rain-fire-blade/rain-fire-blade-duel-v5.gif` und verwendet:

1. `magic` als Vorbereitung,
2. `magicatk` als Angriff,
3. `limitatk` als Abschluss.

Rain und Lasswell stehen auf einer gemeinsamen, aus den Spritegrenzen berechneten
Bodenlinie und blicken einander an. Der Abschluss besitzt eine authorierte
Vorwaertsbewegung. Lasswells getrennte Trefferreaktion startet erst in dem Frame, in
dem die sichtbare Schwertkante seine Trefferposition erreicht. Gegnerreaktionen
zaehlen nicht zu Rains Grenze von drei Quellanimationen.

Diese Regeln bilden den Abnahmestandard fuer die weiteren 19 Karten. Automatische
Positionierung allein reicht nicht aus; jede Karte benoetigt einen geprueften
Kontaktframe und gegebenenfalls ein eigenes Root-Motion-Profil.
