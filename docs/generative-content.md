# Generative Kampagne und Waffen

## Grundsatz

Generative KI gestaltet Kampagnenpraesentation und Waffenvisualisierungen. Sie
entscheidet nicht ueber Kampfregeln, Schaden, Kartenziehen oder Wettbewerbsergebnisse.

## Kampagnengenerierung

Ein regelbasierter Generator erstellt zuerst:

- Kartenstruktur und Verzweigungen
- Begegnungstypen
- Gegner-Archetypen
- Schwierigkeit und Belohnungsbudget
- Ruheplaetze, Haendler und Bosse

Die KI ergaenzt anschliessend:

- Welt- und Akt-Thema
- Orts- und Gegnernamen
- Ereignis- und Dialogtexte
- Verbindungen zu gespeicherten Story-Fakten
- Boss-Persoenlichkeit
- Zusammenfassungen des bisherigen Runs

Jeder akzeptierte Kampagnenentwurf wird gespeichert. Die Mechanik wird ueber den
RunSeed reproduziert; generierte Inhalte werden ueber ihre gespeicherte Version
reproduziert.

Das autoritative Kompositionsbudget richtet sich nach der gewaehlten Laenge und wird
nicht vom Modell geliefert:

| Laenge | Knoten | gemeinsame Belohnungsknoten | maximale Elitepfade | maximale automatische Eliteboni |
| --- | ---: | ---: | ---: | ---: |
| Kurz | 4-6 | 1 | 1 | 1 |
| Standard | 7-9 | 2 | 2 | 2 |
| Lang | 10-12 | 3 | 3 | 3 |

Jeder vollstaendige Weg zum Boss muss alle fuer die Laenge vorgesehenen gemeinsamen
Belohnungsknoten enthalten. Damit kann die KI weder eine Route ohne regulaeren
Fortschritt noch zusaetzliche Beutestationen erzeugen. Die Schwierigkeit bleibt eine
Auswahlhilfe fuer bereits validierte Encounter und vergroessert niemals das
Belohnungsbudget.

Der inzwischen implementierte mechanische Vertrag ist `CampaignBlueprint`. Jeder
Entwurf - handgeschrieben, regelbasiert oder spaeter KI-unterstuetzt - durchlaeuft
dieselbe Validierung: stabile IDs, bekannte Begegnungs- und Kartenreferenzen, keine
Zyklen, keine unerreichbaren Knoten und ein Boss als Ende. Die KI liefert niemals
direkt einen laufenden `CampaignRun`.

## Story-Fakten

Die Kampagne speichert strukturierte Fakten statt sich auf KI-Erinnerung zu
verlassen:

```text
Merciful
Greedy
Honorable
Corrupted
SavedMerchant
BetrayedOrder
```

Die KI darf diese Fakten interpretieren, aber nicht loeschen oder umschreiben.

## Stickfigure- und Waffensystem

Die Stickfigure besitzt ein festes 2D-Rig und vorbereitete Animationen. Die Waffe
wird an einem WeaponSocket befestigt.

Implementierte Start-Waffenklassen:

- Einhandschwert
- Grossschwert
- Stab

`WeaponVisualSpec` beschreibt ausschliesslich die Darstellung: stabile Visual-ID,
Waffenklasse, sichtbare Groesse, Griffpunkt, Farben, Trail und optionales Sprite.
`WeaponVisualRenderer` verwendet dieselbe Spezifikation fuer vorbereitete Platzhalter
und spaetere generierte Bilder. Ein Wechsel erzeugt keine neuen Szenenobjekte und
veraendert weder Moveset noch Kartenwerte.

Aktuelle technische Grenzen fuer generierte Prototypbilder:

- 32 bis 2048 Pixel je Bildseite
- Hochformat
- sichtbare Darstellung maximal 256 × 320 Einheiten im Kampfrigg
- Griffpunkt innerhalb der unteren 35 Prozent
- Standardwaffe als garantierter Fallback
- maximal 8 MB PNG und 16 KB Manifestdaten
- mindestens 5 Prozent transparenter Hintergrund und sichtbarer Rand um die Waffe

Jede Waffenklasse besitzt ein AnimationSet mit mindestens:

- Idle
- LightAttack
- HeavyAttack
- ClassAttack
- Block
- Parry
- Dodge
- Counter
- Hit
- Victory
- Defeat

Viele generierte Waffen teilen dasselbe AnimationSet.

## Waffen-Generierung

Die KI erhaelt eine kontrollierte Vorlage:

```text
WeaponClassId
RigProfile
ShapeDescription
Theme
Material
Rarity
ColorPalette
CanvasSize
AllowedBounds
GripMask
Orientation
OutlineStyle
LightDirection
```

Diese Vorlage ist inzwischen als unveraenderlicher, Unity-unabhaengiger
`WeaponGenerationRequest` implementiert. Der Vertrag enthaelt ausschliesslich
Darstellungswuensche und technische Grenzen: stabile Waffenklassen-ID, Rig-Profil,
Formbeschreibung, Thema, Material,
visuelle Seltenheit, zwei bis sechs RGB-Farben, Hochformat-Leinwand, erlaubte
Waffenflaeche, unteren Griffbereich, Konturstil, Lichtrichtung und einen optionalen
Variations-Seed. Seltenheit und Material sind reine Bildsprache und erzeugen keine
Kampfwerte. Das JSON-Schema liegt unter
`docs/schemas/weapon-generation-request.schema.json`.

`WeaponClassId` ist ein validierter String-Werttyp im Unity-unabhaengigen Content-Modul.
Der versionierte `WeaponClassCatalog` ordnet ihm Anzeigename, kompatible Spielfiguren,
Animationsprofil, Rig-Profil und eine kontrollierte Formbeschreibung zu. Der lokale
KI-Worker akzeptiert deshalb auch kuenftige Klassen-IDs und benoetigt keine fest
codierte Klassenliste. Neue Klassen koennen ein vorhandenes Rig-Profil wiederverwenden;
nur eine wirklich neue Bewegungsart erfordert neue Animationen und ein neues Rig-Profil.

Im Unity-Client wird der aktuelle Katalog atomar aus
`Assets/Resources/Content/weapon-classes.json` geladen. Sein verbindliches Format
liegt unter `docs/schemas/weapon-class-catalog.schema.json`. Neue Klassen, die ein
vorhandenes Rig- und Animationsprofil verwenden, benoetigen dadurch keine Aenderung am
Renderer. Solange noch kein eigenes Bild vorliegt, erzeugt der Client ein neutrales
Fallback-Visual passend zum Rig-Profil.

Die `animationProfileId` wird vor Freigabe des Katalogs gegen den zentralen
`WeaponAnimationProfileCatalog` geprueft. Einhandschwert, Grossschwert und Stab besitzen
getrennte Bewegungsfamilien. Die konkrete Animation wird anhand der ausgeruesteten Waffe
und des bereits entschiedenen Kampf-Beats ausgewaehlt; die Figurenklasse bestimmt sie
nicht mehr. Bossphasen duerfen weiterhin ein ausdrueckliches Praesentationsprofil
ueberlagern.

Das Ergebnis durchlaeuft:

1. Moderation
2. Transparenz- und Hintergrundpruefung
3. Zuschnitt und Groessennormalisierung
4. Ausrichtungs- und Griffpunktpruefung
5. Paletten- und Kontrastpruefung
6. Klassifikation gegen die verlangte Waffenklasse
7. Speicherung und Inhaltsadressierung

Bei Fehlschlag wird erneut generiert oder ein vorbereitetes Standardasset benutzt.
Die aktuelle Laufzeit prueft bereits Dateityp und -groesse, Bildmasse, Orientierung,
Transparenz, sichtbaren Rand, Darstellungsgrenzen, Griffpunkt, Farben und sichere
Dateinamen. Moderation und Inhaltsklassifikation bleiben Aufgaben des spaeteren
serverseitigen Generierungsdienstes.

Ein fertiges Waffenpaket besteht aus genau einem Manifest und der darin benannten
PNG-Datei. Das verbindliche Ausgabeformat liegt in
`docs/schemas/weapon-visual-asset.schema.json`. Beispiel:

```json
{
  "formatVersion": 2,
  "visualAssetId": "generated.sunblade",
  "displayName": "Sunblade",
  "weaponClassId": "weapon.one-handed-sword",
  "imageFileName": "sunblade.png",
  "displayWidth": 28,
  "displayHeight": 176,
  "gripX": 0.5,
  "gripY": 0.05,
  "primaryColor": "#F5F2DC",
  "accentColor": "#F2B84B",
  "trailColor": "#FFD76AFF"
}
```

`WeaponVisualFileLoader` begrenzt jeden Zugriff auf einfache Dateinamen innerhalb
des uebergebenen Paketordners. `WeaponVisualAssetImporter` behandelt den Inhalt als
nicht vertrauenswuerdig. Jeder Fehler liefert einen typisierten Diagnosestatus und
dieselbe validierte Standardwaffe; der Kampf muss deshalb nie auf ein Bild warten und
kann durch ein defektes KI-Ergebnis nicht seine Regeln veraendern. Erfolgreich
dekodierte Laufzeitbilder besitzen ueber das Importergebnis eine explizite Freigabe
ihres Unity-Speichers.

Nach dem Download registriert `GeneratedWeaponVariantRegistry` ein Paket nur dann,
wenn Manifest, Waffenklasse, Transparenz, Bildgrenzen und Spritevertrag erfolgreich
erneut geprueft wurden. Persistiert werden nur Paket-ID, Manifestname, Visual-ID,
Waffenklasse, Anzeigename, Seltenheit und der erlaubte Build-Schluessel; Bilddaten oder
absolute Pfade gelangen nicht
in den Kampagnensnapshot. Beim naechsten neuen Run ersetzt die zuletzt registrierte
Variante den reservierten Waffenbelohnungsplatz. Ein bereits gestarteter Run speichert
seine `ContentVariantId` und bleibt deshalb von spaeteren Registrierungen unberuehrt.
Ist ein gespeichertes Paket nicht mehr vorhanden oder ungueltig, wird dieser Run nicht
stillschweigend mit einer anderen Waffe fortgesetzt.

Der Registry-Katalog v2 speichert den Build-Schluessel neben der Seltenheit. Ein
vorhandener v1-Katalog bleibt lesbar und wird kontrolliert auf den sicheren
Standard-Build `power` abgebildet.

Die erste spielbare Schmiede bleibt vollstaendig lokal. Der Startbildschirm oeffnet
eine eigene UI, in der der Spieler Waffenklasse, einen kuratierten Stil und einen der
festen Builds Kraft, Krit, Blutung, Gift oder Lebensraub waehlt. Der Build bleibt aus
dem Bildauftrag ausgeschlossen und wird erst im lokalen `WeaponForgeDraft` gebunden.
`LocalWeaponForgeClient` sendet den bestehenden versionierten Auftrag ausschliesslich
an `127.0.0.1`. Das erhaltene PNG wird sofort durch denselben Importer geprueft, aber
zunaechst nur als temporaere Vorschau im Speicher gehalten. Ein Stilwechsel, Zurueck
oder eine neue Generierung gibt diese Unity-Ressourcen wieder frei. Erst die explizite
Bestaetigung uebergibt Manifest und PNG an die Registry. Diese validiert erneut,
schreibt das Paket in ihren eigenen Speicherbereich und aktualisiert danach den
Katalog. Ein laufender Run wird dabei nie veraendert.

Waehrend der lokalen Inferenz sperrt die Schmiede alle Aktionen, entfernt eine alte
Vorschau und zeigt einen rotierenden, pulsierenden Aktivitaetsindikator. Kurze Texte
erklaeren die lokale Berechnung und Qualitaetspruefung, ohne einen nicht messbaren
Prozentfortschritt vorzutaeuschen. Nach Erfolg zeigt die Quellenzeile die tatsaechlich
benoetigte Kandidatennummer. Beim Ausblenden oder Zerstoeren des Screens wird die
Coroutine beendet; eine versionierte Callback-Grenze ignoriert verspaetete Antworten.

## Trennung von Mechanik und Darstellung

```text
WeaponInstance
├── MechanicalTemplateId
├── VisualAssetId
├── WeaponClassId
├── DisplayName
└── GenerationMetadata
```

MechanicalTemplateId bestimmt alle Spielwerte. VisualAssetId bestimmt nur das
Aussehen. Die KI darf keine Mechanik ueber Namen oder Bildinhalt veraendern.

## Laufzeit und Auslieferung

- Generierung erfolgt serverseitig, niemals mit einem geheimen Schluessel im Client.
- Bilder werden vor dem Einsatz validiert und gespeichert.
- Der Client laedt fertige Assets und speichert sie lokal im Cache.
- Kein Kampf wartet auf einen laufenden Generierungsauftrag.
- Jeder KI-Schritt besitzt Timeout, Kostenlimit und Ersatzinhalt.
- Anbieter und Modell bleiben durch Adapter austauschbar.

Der serverseitige Ablaufkern ist im Modul `Game.Generation` implementiert. Ein Auftrag
durchlaeuft persistierte, revisionsgeschuetzte Zustaende:

```text
Queued
  -> Moderating
  -> CheckingBudget
  -> Generating
  -> Validating
  -> Completed
```

Moderation und Budget koennen den Auftrag als `Rejected` beenden. Timeout,
Anbieterfehler, ungueltige Ausgabe, Speicherfehler oder ein abgebrochener Worker
enden mit einem stabilen `FailureCode`. Externe Fehlermeldungen werden nicht direkt
in den Job uebernommen.

`IWeaponGenerationJobStore` vereint Persistenz und Warteschlange. Sein spaeterer
Datenbankadapter muss das Einreihen atomar ausfuehren und beim Beanspruchen eines Jobs
eine ablaufende Lease verwenden. So bearbeiten parallele Worker denselben Auftrag
nicht doppelt und abgestuerzte Worker blockieren ihn nicht dauerhaft. Moderation,
Kostenreservierung, Bildanbieter, Servervalidierung und Assetspeicher sind getrennte
Ports. Der jetzige Stand verwendet ausschliesslich Testadapter und enthaelt weder
API-Schluessel noch eine Bindung an einen Bildanbieter.

### Lokaler KI-Worker

Der erste lokale Anbieter besteht aus zwei getrennten Adaptern:

- `Game.Generation.LocalAi` uebersetzt den bestehenden Anbieter-Port in einen
  loopback-beschraenkten HTTP-Aufruf.
- `services/weapon_ai_worker` validiert denselben JSON-Vertrag, baut einen
  versionierten Bild-Prompt und liefert das PNG mit Modellmetadaten zurueck.

Der Worker verwendet vorerst den deterministischen Engine-Namen
`procedural-placeholder-v1`. Damit lassen sich Netzwerkvertrag, Timeouts,
Validierung, Metadaten und Import testen, ohne bereits Modellgewichte herunterzuladen.
Die Engine-Grenze wird anschliessend durch einen Diffusers-Adapter fuer SDXL plus
projektbezogenes Waffen-LoRA ergaenzt. Die C#-Anwendung und der Job-Workflow muessen
dafuer nicht geaendert werden.

Der optionale `SdxlWeaponEngine` implementiert diese Grenze inzwischen. Er laedt
explizit die offiziellen FP16-Gewichte und verwendet Model-CPU-Offloading sowie
VAE-Slicing/-Tiling fuer Grafikkarten mit begrenztem
VRAM. Gleichzeitige GPU-Auftraege werden innerhalb des Prozesses serialisiert, damit
parallele HTTP-Anfragen den Grafikspeicher nicht mehrfach belegen. Ein lokaler,
kantenbasierter Freisteller wandelt den angeforderten einfarbigen Hintergrund in
Transparenz um; die bestehende Server- und Unity-Validierung bleibt danach weiterhin
verbindlich. Der Placeholder bleibt Standard, bis die optionale SDXL-Umgebung
installiert und der Worker explizit mit `--engine sdxl` gestartet wird.

Der lokale SDXL-Pfad ist auf einer CUDA-Grafikkarte mit 8 GB VRAM end-to-end erprobt.
Da CPU-Offloading vor allem den ersten Denoising-Schritt stark verlaengern kann, erlaubt
die Schmiede bis zu fuenf Minuten pro Anfrage. Die Qualitaetsgrenze prueft neben
Transparenz und verbundenen Komponenten auch das Seitenverhaeltnis der sichtbaren
Silhouette. Dadurch werden aneinanderhaengende Mehrfachwaffen erkannt, die eine reine
Komponentenzaehlung faelschlich als einzelnes Objekt behandeln wuerde. Solche Ergebnisse
enden als retry-faehiges `422 invalid_output` und gelangen nie in die Unity-Vorschau.

Das KI-Modell wird ausschliesslich im Worker geladen. Modell- und LoRA-Version,
Promptversion, Seed und spaeter die verwendeten Inferenzparameter gehoeren zu den
gespeicherten Generierungsmetadaten. Modellgewichte und lokale Caches werden nicht in
Git eingecheckt.

### LoRA-Datensatz

Die lokale Vorbereitungspipeline nimmt ausschliesslich eigene oder passend lizenzierte
Referenzbilder an. Sie arbeitet klassenweise, veraendert keine Quelldatei und schreibt
immer in einen neuen Ausgabeordner. Bilder mit unklarem Hintergrund, mehreren grossen
Objekten, breiter Collage-Silhouette, zu geringer sichtbarer Aufloesung oder identischem
Bildinhalt werden mit Begruendung abgelehnt. Akzeptierte Motive werden mittig auf
`512 x 768` normalisiert und erhalten eine kontrollierte Caption mit dem Triggerwort
`scrlweapon`; optionale Beschreibungen aus gleichnamigen Textdateien duerfen nur
sichtbare Gestaltungsmerkmale ergaenzen.

`manifest.jsonl` bildet die spaetere Trainingsschnittstelle. `dataset-report.json`
dokumentiert angenommene und verworfene Dateien, ohne absolute Benutzerpfade zu
speichern. Rohbilder und vorbereitete Daten bleiben lokal und ausserhalb der
Versionsverwaltung. Damit ist Datenqualitaet ein eigener, pruefbarer Schritt und nicht
mit dem spaeteren Trainingsskript gekoppelt.

Der erste lokale Ausgangssatz benoetigt keine externen Kunstwerke. Ein deterministischer
Generator kombiniert eigene Klingen-, Parierstangen-, Griff-, Knauf- und Farbbausteine
zu beschrifteten transparenten Schwertgrafiken. Generatorversion, Seed, Bildhash und
Komponentenwahl werden im `source-manifest.json` festgehalten. Derselbe Lauf ist damit
reproduzierbar und seine Herkunft vollstaendig nachvollziehbar. Externe CC0-Referenzen
koennen spaeter bewusst kuratiert ergaenzt werden, ohne diesen Basissatz zu ersetzen.

Das lokale SDXL-LoRA-Training trennt Planung, Feature-Cache und Optimierung. Der Plan
prueft Manifest, Captions, Dateigrenzen und Bildhashes und speichert nur reproduzierbare
Parameter. VAE und beide Textencoder berechnen ihre Merkmale vor dem eigentlichen Lauf;
waehrend der Optimierung liegt deshalb nur das FP16-UNet mit Rank-8-Adaptern auf der GPU.
Gradient-Checkpointing und Min-SNR-Gewichtung begrenzen Speicherverbrauch und
stabilisieren kleine Datensaetze. Das Basismodell sowie die Textencoder bleiben
unveraendert.

Checkpoints werden nur an vollstaendigen Optimierungsschritten atomar geschrieben und
enthalten Adapter-, Optimizer-, Loss-Scaler- und Zufallszustand. Eine Fortsetzung muss
exakt zum gespeicherten Plan passen. Der auf der RTX 2070 Super ausgefuehrte
End-to-End-Smoke-Test belegte etwa 5,21 GB VRAM und erzeugte ein direkt von Diffusers
ladbares `pytorch_lora_weights.safetensors`. Der anschliessende vollstaendige Lauf mit
96 Bildern und 800 Schritten benoetigte 1161 Sekunden, maximal 5,295 GB VRAM und
erzeugte 46.615.272 Byte Gewichte mit 1120 Adaptertensoren.

### LoRA-Inferenz und Abnahme

Der Worker akzeptiert ein LoRA nur als vollstaendiges, hashgebundenes Artefakt. Vor dem
Laden muessen Basismodell, Triggerwort, abgeschlossene Schrittzahl, Dateigroesse und
SHA-256-Pruefsumme zum Trainingsbericht passen. Absolute lokale Pfade werden nicht in
Antwortmetadaten uebernommen. Das Triggerwort aus dem Bericht wird automatisch vor den
normalen, weiterhin anbieterunabhaengigen Waffenprompt gesetzt.

Ein reproduzierbarer A/B-Test mit derselben Einhandschwert-Anfrage und Seed 42 ergab:
SDXL Base erzeugte eine breite Konzepttafel mit mehreren Waffen und wurde verworfen;
das trainierte LoRA bei Staerke `1.0` erzeugte genau eine aufrechte, freigestellte
Waffe und bestand die automatische Abnahme. Bei vier geprueften LoRA-Seeds bestand ein
Kandidat die vollstaendige automatische und visuelle Abnahme. Zwei Mehrfachwaffen und
ein Kandidat mit grossen Hintergrundresten wurden verworfen. Das ist fuer den ersten
lokalen Prototyp ein belegter Fortschritt, aber noch kein Produktionsqualitaetsniveau.
Die Schmiede muss deshalb mehrere Seeds versuchen und darf nur bestandene Kandidaten
anzeigen.

Die Hintergrundpruefung verlangt mindestens 50 Prozent transparente Leinwand. Fuer die
Fehlersuche kann der Worker opt-in Rohbild und Freistellung verworfener Kandidaten in
einen Diagnoseordner schreiben; im Normalbetrieb bleiben verworfene Bilder fluechtig.

Der produktive lokale Worker kapselt diese Kandidatensuche als Decorator um die
Bildengine. Ein Auftrag verwendet hoechstens vier Versuche. Der explizit angeforderte
Seed bleibt der erste Kandidat; weitere Seeds werden deterministisch aus Request-ID,
Start-Seed und Versuchsnummer abgeleitet. Nur `InvalidGeneratedImageError` ist
wiederholbar. Zeitueberschreitungen, belegte Engine, Modell- und Geraetefehler brechen
sofort ab. Erfolgsantworten nennen den tatsaechlich verwendeten Seed und die Anzahl der
Versuche in Metadaten und HTTP-Headern. Damit bleibt ein Ergebnis reproduzierbar, ohne
einen technischen Defekt durch teure Wiederholungen zu verdecken.

### Kampagnen-Generierungsworkflow

`CampaignGenerationRequest` beschreibt nur Request-ID, Thema, expliziten BCP-47-
Sprachcode, Zielumfang, Kompositionsschwierigkeit und Seed. Schwierigkeit ist ein Hinweis fuer die Auswahl
bereits vorhandener Begegnungen und darf weder Lebenspunkte noch Karten- oder
Schadenswerte veraendern.

Ein `ICampaignDraftProvider` liefert einen begrenzten Entwurf aus Knoten, Verbindungen,
kurzen atmosphaerischen Beschreibungen, bekannten Encounter-IDs und Belohnungsvorlagen.
Der `CampaignDraftCompiler` behandelt diesen Entwurf als unvertrauenswuerdig. Er prueft
Umfang, IDs, Namen, Beschreibungslaengen, Bossanzahl,
Belohnungsanzahl, bekannte Referenzen sowie den azyklischen und vollstaendig erreichbaren
Graphen. Belohnungen enthalten im Modelloutput keine Werte: Sie referenzieren eine
versionierte Vorlage aus dem Inhaltskatalog, aus der der Compiler Karten-ID,
Waffenklasse, Visual-ID und Seltenheit kopiert.

Bei einem ungueltigen ersten Entwurf erhaelt der Anbieter genau einen Reparaturversuch
mit stabilen Fehlercodes. Ein weiterer ungueltiger Entwurf, Timeout oder Anbieterfehler
liefert die bereits validierte Standardkampagne. Eine explizite Abbruchanforderung des
Aufrufers wird dagegen weitergereicht und startet keinen versteckten Fallback. Der
deterministische `TemplateCampaignDraftProvider` prueft diesen kompletten Vertrag,
bevor ein lokales Sprachmodell angeschlossen wird.

Der lokale Kampagnen-Worker stellt denselben Ablauf ueber zwei versionierte JSON-Endpunkte
bereit: Erzeugung und einmalige Reparatur. Der C#-Adapter akzeptiert ausschliesslich eine
Loopback-Adresse und sendet neben Thema, Laenge, Schwierigkeit und Seed nur erlaubte
Encounter- und Belohnungsvorlagen. Der Worker weist unbekannte Felder und unbeschraenkte
Payloads ab. Seine Ausgabe durchlaeuft trotzdem immer noch den autoritativen
`CampaignDraftCompiler` im Spiel.

Als erster Open-Weight-Pfad dient `qwen3:4b` ueber einen austauschbaren Ollama-Adapter.
Das Modell wird mit niedriger Temperatur, festem Seed, erzwungenem JSON-Schema und einem
Prompt ohne Mechanikwerte angesprochen. Fuer diese kleine Modellklasse legt der Worker
zuerst eine garantiert gueltige Slotstruktur mit kontrollierten Diamantpfaden fest.
Jeder Diamant verbindet einen normalen, sicheren Kampf mit einem Elite-Risikokampf,
der bei einem Sieg automatisch genau eine vertrauenswuerdige Bonusbelohnung vergibt.
Die KI benennt die Slots thematisch und waehlt nur aus den pro Slot erlaubten Encounter-
und Belohnungs-IDs; Knoten-IDs, Rollen, Verbindungen, Risiko und Belohnungsanzahl
kompiliert der Worker
deterministisch. Freie, vom Modell entworfene Topologien bleiben einer spaeteren
Schema-Version mit eigener Validierung vorbehalten.

Knotennamen muessen innerhalb einer Route eindeutig, in der Sprache des Themas und fuer
ihren Knotentyp passend sein. Der Prompt unterscheidet gefaehrliche Orte oder
Konfrontationen, sichere Belohnungsorte, Elitebedrohungen und das finale Bossduell.
Zusaetzlich normalisiert der C#-Compiler jeden Namen und lehnt sowohl Duplikate als auch
kopierte Anzeigenamen aus dem Encounter-Katalog ab. Diese Fehler loesen den einzigen
erlaubten Reparaturversuch aus und werden nicht nur durch Prompt-Formulierungen
abgesichert.

Jede Beschreibung ist ein reines Praesentationsfeld mit hoechstens 160 Zeichen. Sie
wird zusammen mit dem Blueprint gespeichert und auf der Kampagnenkarte angezeigt, hat
aber keinen Eingang in Encounterwahl, Schaden, Karten oder Belohnungswerte. Das
Worker-Protokoll fordert Beschreibungen und eine eindeutige Ausgabesprache ab
Formatversion 2. Beim Laden eines alten
lokalen Archivs ohne Beschreibung dient der vorhandene Knotenname als Ersatztext.

Ollama und das Modell sind optionale lokale Laufzeitbausteine; ohne sie prueft der
deterministische Worker weiterhin den gesamten HTTP-Vertrag. Ist das Modell nicht
erreichbar oder bleibt seine Ausgabe ungueltig, wird die validierte Standardkampagne
verwendet. Der lokale End-to-End-Test mit Ollama 0.40.8 und `qwen3:4b` erzeugte eine
vollstaendige kurze Kampagne in wenigen Sekunden und verwendete ausschliesslich die
vorgegebenen IDs. Ein weiterer Qualitaetstest mit einer mittleren deutschen Kampagne
lieferte acht eindeutige Knotennamen und kopierte keinen der vier Encounter-Namen.

## Vertical-Slice-Umfang

- authorbare Ganzkoerper-Stickfigure-Sprite-Sheets
- drei Waffenklassen
- mindestens ein starkes Angriffsset pro Waffenklasse
- universelle Verteidigungsbewegungen
- fuenf vorbereitete VFX-Themen
- etwa 20 generierte und validierte Waffen
- eine kurze generierte Kampagne mit festem Ersatzinhalt und sicheren Ersatztexten
