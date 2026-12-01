# Karten- und Deckkatalog

## Ziel

Karteninhalt wird als Daten gepflegt. Der Kampfcode kennt weder JSON noch Unity
`ScriptableObject`s. Dadurch kann dieselbe validierte Inhaltsstruktur spaeter aus
lokalen Dateien, einem Backend oder einem Editorwerkzeug stammen.

```text
prototype-content.json
        |
UnityGameContentLoader       JSON-Adapter und Versionspruefung
        |
GameContentCatalog           Karten, Decks, Encounters und Kampagnenblueprints
        |                    |                    |
CardDefinition              EncounterDefinition  CampaignBlueprint
        |                    |                    |
CombatEffectResolver        EncounterPhase       CampaignRun
                             |
                     EnemyPlanStrategy
```

Die aktuelle Quelldatei liegt unter
`client/UnityClient/Assets/Resources/Content/prototype-content.json`. Das zugehoerige
Schema ist `docs/schemas/game-content.schema.json`.

## Eine Karte mit bestehenden Effekten anlegen

Eine neue Karte benoetigt eine global stabile `id`, einen Anzeigenamen, einen
Einsatzbereich und mindestens einen Effekt. Angriffskarten besitzen `attackType`,
Verteidigungskarten `defenseType`. Fuer einen neuen Eintrag mit bereits
unterstuetztem `DirectDamage` ist keine C#-Aenderung erforderlich:

```json
{
  "id": "core.attack.light.standard",
  "displayName": "Leichte Karte",
  "playArea": "Attack",
  "attackType": "Light",
  "tags": ["precision"],
  "effects": [
    { "type": "DirectDamage", "amount": 2 }
  ]
}
```

Der aktuelle Katalog unterstuetzt `DirectDamage`, `BonusDamage`, `LifeSteal`,
`Healing` und `Shield`. `LifeSteal.amount` ist der Prozentsatz des tatsaechlich
verursachten Schadens. Ein Schild verwendet immer `amount: 1` und darf nur auf einer
Verteidigungskarte liegen.

Optionale `tags` beschreiben die spielerische Rolle einer Karte, nicht ihre Wirkung.
Aktuell verwendet der Prototyp `precision`, `forceful`, `multi-hit`, `toxic`,
`vampiric` und `recovery`. Waffen-Synergien referenzieren diese stabilen Tags statt
konkreter Karten-IDs. Dadurch profitieren neue Karten automatisch von einem Build,
wenn sie denselben Tag tragen. Tags muessen eindeutig sein und duerfen nur
Kleinbuchstaben, Ziffern und Bindestriche enthalten.

Ein Deck verweist nur auf Karten-IDs und Anzahl. Konkrete `CardInstance`-IDs werden
beim Erstellen des Matches deterministisch erzeugt.

Eine `EncounterDefinition` verbindet eine stabile Encounter-ID mit Anzeigename,
Gegnerklasse, Deck-ID und mindestens einer typisierten Phase. Jede Phase besitzt eine
stabile ID, einen Anzeigenamen, eine absteigende Lebenspunktschwelle und einen
Planstil. Der Content legt damit fest, *welches* Verhalten verwendet wird, enthaelt
aber weder ausfuehrbaren Code noch einen direkten Plan. Aktuell existieren die
Planstile `Training`, `Adaptive` und `Combo`.

Die erste Phase beginnt immer bei 100 Lebenspunkten. Weitere Phasen werden aktiv,
sobald die gegnerischen Lebenspunkte auf oder unter ihre Schwelle fallen. Der
Prototypboss wechselt bei 50 Lebenspunkten von `Der Schleier` mit `Adaptive` zu
`Entfesselte Finsternis` mit `Combo`.

## Validierung

Der gesamte Inhalt wird vor dem Matchaufbau geladen und als Einheit validiert:

- Katalog- und Deckversion muessen unterstuetzt sein.
- Karten- und Deck-IDs duerfen nicht doppelt vorkommen.
- Jede Karte benoetigt mindestens einen bekannten Effekt.
- Karten-Tags muessen syntaktisch gueltig und innerhalb einer Karte eindeutig sein.
- Jede Karte benoetigt genau den zu ihrem Einsatzbereich passenden Angriffs- oder
  Verteidigungstyp.
- Jeder Deckeintrag muss auf eine vorhandene Karte zeigen.
- Kartenanzahlen muessen positiv sein.
- Konkrete Karteninstanzen erhalten eindeutige, reproduzierbare IDs.
- Begegnungen muessen bekannte Decks und unterstuetzte Klassen nutzen.
- Jede Begegnung braucht mindestens eine Phase; Phasen-IDs muessen eindeutig und ihre
  Lebenspunktschwellen strikt absteigend sein. Die erste Schwelle muss 100 betragen.
- Jede Phase muss einen unterstuetzten Planstil nutzen.
- Jeder Kampfknoten muss auf eine bekannte Begegnung zeigen.
- Kampagnenknoten muessen erreichbar und azyklisch verbunden sein.
- Endknoten muessen Bosskaempfe sein.
- Jede Belohnung besitzt eine stabile Auswahl-ID und einen bekannten Typ.
- Kartenbelohnungen muessen auf bekannte Karten verweisen.
- Waffenbelohnungen muessen auf eine bekannte, fuer den Swordsman kompatible
  Waffenklasse verweisen, eine stabile Visual-Asset-ID besitzen und eine bekannte
  Seltenheit (`Common`, `Rare`, `Epic` oder `Legendary`) verwenden.

Fehler brechen den Start mit einer klaren Diagnose ab. Es gibt keinen teilweise
geladenen Katalog und kein stilles Ueberspringen fehlerhafter Karten.

## Einen neuen Effekttyp hinzufuegen

Ein wirklich neuer Regelbaustein ist bewusst eine Codeaenderung. Dafuer werden
gemeinsam angepasst:

1. `CardEffectType` und die Factory in `Game.Domain`.
2. Die Stufenzuordnung in `CombatResolutionOrder`.
3. `CombatEffectResolver` samt Domain-Tests.
4. Die JSON-Zuordnung in `UnityGameContentLoader`.
5. Das JSON-Schema und gegebenenfalls die Ereignisdarstellung.

So koennen Inhaltsdaten keine beliebigen Regeln oder Code ausfuehren. Generative KI
darf spaeter nur Daten vorschlagen, die denselben Katalog und dieselbe Validierung
durchlaufen.

## Versionierung

Jedes Inhaltspaket besitzt eine `version`. Beim Erstellen eines Matches wird diese als
validierter `ContentVersion`-Wert unveraenderlich in `MatchState` und `CampaignRun`
uebernommen. Speicherstaende, Replays und Netzwerkspiele koennen dadurch vor dem Laden
explizit gegen den verfuegbaren Katalog geprueft werden. Inkompatible Versionen werden
nicht automatisch umgedeutet.

Die Einfuehrung der Encounter-Definitionen hat den Prototypkatalog von
`prototype-0.1` auf `prototype-0.2` angehoben. Datengetriebene Encounter-Phasen hoben
ihn auf `prototype-0.3` an. Angriffs- und Verteidigungskarten sowie das erste
Spezialeffektpaket verwenden `prototype-0.4`. Gemischte Karten- und
Waffenbelohnungen verwenden `prototype-0.5`. Persistente Waffenvarianten und ihre
Seltenheit verwenden `prototype-0.6`. Karten-Tags und Waffen-Synergien verwenden
`prototype-0.7`. Alte Test-Speicherstaende werden daher nicht still mit geaenderten
Regeln fortgesetzt.
