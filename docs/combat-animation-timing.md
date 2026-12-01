# Timingvertrag fuer Kampfanimationen

## Ziel

Jeder sichtbare Kampf-Beat verwendet dieselben acht Phasen. Waffenprofile duerfen
deren Dauer datengetrieben veraendern, aber weder Kampfregeln noch Reihenfolge der
bereits aufgeloesten Events beeinflussen.

Die Timeline wird bei `1x` in Sekunden angegeben. `0.5x` und `1.5x` skalieren nur die
Wiedergabe. Schaden, Initiative, Zeiger und Replay bleiben unveraendert.

## Verbindliche Phasen

| Phase | Aufgabe | Kino-Informationsimpuls |
|---|---|---|
| Engagement | Kamera und Figuren auf den naechsten Vergleich ausrichten | kein HUD |
| Anticipation | Waffe oder Zauber lesbar vorbereiten | kein HUD; Pose und VFX muessen die Aktion tragen |
| Strike | Bewegung bis zum Kontakt ausfuehren | kein HUD |
| HitStop | Kontakt fuer Gewicht sehr kurz einfrieren | Treffer-VFX und optional kleine Zahl starten |
| Contact | Flash, VFX, Audio und Lebenspunkte synchronisieren | geaenderte LP beziehungsweise Status kurz einblenden |
| Reaction | Trefferreaktion oder Initiativewechsel zeigen | Impuls ausblenden; optionaler Konterhinweis |
| Recovery | Pose und Kamera fuer den Folge-Beat vorbereiten | wieder vollstaendig freie Buehne |
| Settle | nur ausserhalb einer laufenden Kette kurz stabilisieren | kein HUD |

## Referenzwerte: Einhandschwert

Die vorhandene `DefaultCombatMotionLibrary` ist der autoritative Datensatz. Folgende
Gesamtdauern sind daraus fuer einen normalen Treffer abgeleitet:

| Beat | Zielbereich | aktueller Wert |
|---|---:|---:|
| leichter Einzelangriff | 1,30-1,60 s | 1,475 s |
| schwerer Einzelangriff | 2,00-2,40 s | 2,235 s |
| Klassenangriff | 1,60-2,00 s | 1,795 s |
| Combo-Folgeangriff | 0,80-1,10 s | 0,840-1,015 s |
| Combo-Finisher | 1,80-2,30 s | 1,905 s |

Ein Konter ersetzt Kontakt und Reaktion durch betonte Konterphasen. Beim leichten
Einhandschwert-Angriff steigt die Gesamtdauer dadurch von 1,475 auf 1,735 Sekunden.
Es gibt keine zusaetzliche feste Wartezeit; der neue Angreifer uebernimmt danach direkt.

## Pacing-Regeln

- Ein schwerer Einzelangriff dauert laenger als ein leichter Einzelangriff.
- Eine Combo-Folgeaktion ist kuerzer als ein leichter Einzelangriff.
- Ein Finisher ist klar schwerer als ein Folgeangriff, bleibt aber unter einer
  kuenstlichen Zwischensequenz.
- Innerhalb einer Angriffskette werden `Engagement` und `Settle` stark gekuerzt.
- Konterkontakt und Konterreaktion sind laenger als ein normaler Trefferkontakt, damit
  Augenblitz und Initiativewechsel lesbar bleiben.
- Hit Stop bleibt ein kurzer Akzent und darf keine sichtbare Ladepause erzeugen.
- Grossschwert- und Bossprofile duerfen die Referenzbereiche fuer mehr Gewicht
  ueberschreiten, muessen aber dieselben relativen Regeln einhalten.
- Projektilangriffe verwenden dieselbe Phasenfolge. Flugzeit liegt in `Strike` und
  erzeugt keine eigene Regelphase.
- Karten- und Statuseffekte verlaengern nur ihre zugeordnete Darstellungsphase; sie
  duerfen den naechsten Combat Beat nicht neu berechnen.

## Datenquelle und Erweiterung

Die Werte liegen im Unity-Asset
`Resources/CombatAnimation/DefaultCombatMotionLibrary.asset`. Jeder Eintrag besteht
aus einem stabilen Animationsprofil, einem Slot und den Phasenwerten. Neue
Waffenklassen koennen neue Profile oder vorhandene Bewegungsfamilien verwenden, ohne
den `CombatAnimationDirector` zu veraendern.

`CombatAnimationTimeline.ResolveTotalDuration` liefert die sichtbare Gesamtdauer eines
Beats fuer Diagnose und Tests. Regressionstests sichern die Pacing-Beziehungen ab,
ohne jede einzelne Zahl hart im Animationscode zu duplizieren.

## Signaturketten

Eine Signaturkette ersetzt nicht den Acht-Phasen-Vertrag. Sie weist den bereits
aufgeloesten Beats nur Phrasenrollen zu, die ein Waffenprofil optional unterstuetzt.
Die erste Signatur `combo.five-light-rush` verwendet beim Einhandschwert:

1. Rush-Opener
2. Kreuzschnitt
3. Launcher
4. Luft-Folgeangriff
5. Boden-Finisher

Launcher, Luftlage und Bodenlage werden als gekoppelte Angreifer-/Verteidigerreaktion
dargestellt. Unterstuetzt eine Waffenklasse die Signatur nicht, verwendet sie ohne
Fehler ihre regulaeren modularen Combo-Slots.

## Abnahmekriterien

- Bei `1x` bleibt ein leichter Angriff inklusive Reaktion unter 1,6 Sekunden.
- Ein schwerer Angriff ist vor dem Kontakt bereits an seiner Antizipation erkennbar.
- Eine fuenfteilige Kette besitzt keine fuenf vollstaendigen Neustarts von Kamera und
  Figurenposition.
- Nach einem Konter ist die neue Initiative ohne Textprotokoll erkennbar.
- Aenderungen am Motion-Library-Asset koennen die Regeln, Lebenspunkte oder Zeiger
  nicht beeinflussen.
- Pacing-Regressionen werden in EditMode-Tests erkannt.
