# Local Weapon AI Worker

Der Worker bildet die lokale, Python-basierte Grenze fuer Waffenbilder. Er bindet
ausschliesslich an `127.0.0.1` und hat keine Verbindung zu Kampfregeln oder Kartenwerten.

Aktuell verwendet er `procedural-placeholder-v1`. Dieser deterministische Renderer ist
bewusst noch kein KI-Modell: Er macht den HTTP-Vertrag, Validierung, Fehlerbehandlung und
die komplette Importkette testbar, bevor Modellgewichte installiert werden. Der naechste
Engine-Adapter wird SDXL und spaeter das eigene Waffen-LoRA ueber Diffusers laden.

Starten:

```powershell
python -m services.weapon_ai_worker --port 8765
```

SDXL-Umgebung installieren und CUDA pruefen:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\setup-ai-worker.ps1
```

Das Modell einmalig in den lokalen, von Git ausgeschlossenen Cache laden:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\setup-ai-worker.ps1 -DownloadModel
```

Echten lokalen Modell-Worker starten:

```powershell
$env:HF_HOME = Join-Path $PWD '.model-cache\huggingface'
.\.venv\Scripts\python.exe -m services.weapon_ai_worker --engine sdxl --port 8765
```

Das aktuelle SDXL-Vorschauprofil rechnet intern mit `384 x 576` und 12 Schritten.
Nach der Hintergrundentfernung wird die einzelne Waffe proportional in die erlaubten
Grenzen der angeforderten Leinwand gesetzt. Das fertige transparente PNG behaelt damit
die im Auftrag angeforderte Groesse. Ein langsameres Qualitaetsprofil kann spaeter
ergaenzt werden, ohne den Vertrag mit Unity zu veraendern.

Auf einer 8-GB-Grafikkarte verwendet die Pipeline CPU-Offloading. Modellstart und erste
Generierung koennen deshalb mehrere Minuten dauern; der Unity-Client wartet bis zu fuenf
Minuten. Der Worker lehnt Ergebnisse als `422 invalid_output` ab, wenn Hintergrund,
Objektanzahl oder die schmale aufrechte Waffensilhouette nicht stimmen. Eine erneute
Generierung verwendet einen neuen Seed. SDXL Base ist damit technisch integriert, fuer
eine konstant hohe Trefferquote bleibt ein eigenes Waffen-LoRA der naechste Qualitaetsschritt.

Zur Laufzeit laedt die Engine SDXL Base und den MIT-lizenzierten
`madebyollin/sdxl-vae-fp16-fix` ausschliesslich aus dem lokalen Modell-Cache. Der
FP16-VAE vermeidet das speicherintensive Hochstufen des Standard-VAE auf FP32. Nach
dem einmaligen Setup ist fuer die Bildgenerierung keine Internetverbindung erforderlich.

Einen reproduzierbaren Beispielauftrag direkt erzeugen:

```powershell
$env:HF_HOME = Join-Path $PWD '.model-cache\huggingface'
.\.venv\Scripts\python.exe -m services.weapon_ai_worker.generate_sample `
  .\examples\weapon-generation\solar-knight-sword.json `
  .\output\generated-weapons
```

Neben dem PNG entsteht eine Metadatendatei mit Modell, Prompt, Seed-Bezug,
Generierungsdauer und SHA-256 des Bildes.

Mehrere Seeds gegen einen bereits laufenden Worker pruefen:

```powershell
.\.venv\Scripts\python.exe -m services.weapon_ai_worker.request_candidates `
  .\examples\weapon-generation\solar-knight-sword.json `
  .\output\generated-weapons 99 101 202 404
```

Nur Kandidaten, die Hintergrund- und Ein-Objekt-Pruefung bestehen, werden als PNG
und Metadatendatei gespeichert. Abgelehnte Seeds werden lediglich protokolliert.

## LoRA-Trainingsdaten vorbereiten

Eigene oder nachweislich lizenzierte Referenzbilder kommen klassenweise in einen
Quellordner. Eine gleichnamige optionale `.txt`-Datei kann kurze sichtbare Merkmale
beschreiben. Die Vorbereitung veraendert die Quellen nicht. Sie entfernt einfache
Hintergruende, lehnt Mehrfachwaffen, Duplikate und zu kleine Motive ab, vereinheitlicht
akzeptierte Bilder auf `512 x 768` und erzeugt Captions sowie einen Pruefbericht.

Fuer einen rechtlich und technisch kontrollierten Startdatensatz erzeugt der Worker
eigene Schwertgrafiken aus kombinierbaren Klingen, Parierstangen, Griffen, Knaufen und
Farbthemen. Seed, Generatorversion und jede Kombination stehen im lokalen
`source-manifest.json`:

```powershell
.\.venv\Scripts\python.exe -m services.weapon_ai_worker.generate_procedural_sources `
  .\training\weapon-lora\source `
  --count 48 `
  --seed 1701
```

Ohne Klassenfilter entstehen 48 Einhandschwerter und 48 Grossschwerter. Ein erneuter
Lauf ueberschreibt niemals einen bestehenden Quellordner. Derselbe Seed erzeugt
bitidentische Bildinhalte und Beschreibungen.

```powershell
.\.venv\Scripts\python.exe -m services.weapon_ai_worker.prepare_lora_dataset `
  .\training\weapon-lora\source\one-handed-sword `
  .\training\weapon-lora\prepared\one-handed-sword-v1 `
  --weapon-class one-handed-sword `
  --trigger-token scrlweapon
```

Fuer die zweite Klasse wird derselbe Befehl mit den Ordnern `greatsword` und
`greatsword-v1` sowie `--weapon-class greatsword` ausgefuehrt. Quellbilder und
vorbereitete Trainingsdaten bleiben lokal und sind von Git ausgeschlossen.
`dataset-report.json` listet jede Annahme und Ablehnung nachvollziehbar auf. Fuer die
erste LoRA-Version sind 30 bis 60 sauber freigestellte, stilistisch zusammenpassende
Einzelwaffen pro Klasse ein sinnvoller Startpunkt. Die folgende Trainingsroutine
verwendet ausschliesslich diesen geprueften Datensatz.

## SDXL-LoRA lokal trainieren

Das 8-GB-Profil berechnet Bild-Latents und die Merkmale beider SDXL-Textencoder einmal
vorab. Danach werden VAE und Textencoder aus dem Grafikspeicher entfernt. Trainiert
werden nur Rank-8-LoRA-Adapter im UNet; Textencoder und Basismodell bleiben unveraendert.
Der echte Ein-Schritt-Test auf der RTX 2070 Super benoetigte etwa 5,21 GB VRAM.

Den vollstaendigen Lauf fuer beide Schwertklassen starten:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\train-weapon-lora.ps1
```

Das Standardprofil verwendet 96 Bilder, 800 Optimierungsschritte, FP16,
Gradient-Checkpointing, Min-SNR-Gewichtung mit Gamma 5 und einen festen Seed. Der erste
Start baut einen inhaltsadressierten Feature-Cache. Alle 100 Schritte entsteht ein
atomarer Checkpoint. Nach einer Unterbrechung wird derselbe Lauf fortgesetzt mit:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\train-weapon-lora.ps1 -Resume
```

Plan, Checkpoints, Abschlussbericht und `pytorch_lora_weights.safetensors` liegen unter
`services/weapon_ai_worker/models/scrlweapon-sdxl-lora-v1` und bleiben lokal. Ein
vorhandener Lauf wird ohne ausdrueckliches `-Resume` niemals ueberschrieben.

Der erste vollstaendige Lauf wurde mit allen 96 Bildern und 800 Schritten erfolgreich
abgeschlossen. Er dauerte 1161 Sekunden, belegte maximal 5,295 GB VRAM und erzeugte
46.615.272 Byte Diffusers-kompatible LoRA-Gewichte mit 1120 Adaptertensoren.

Pruefen:

```powershell
python -m unittest discover -s services/weapon_ai_worker/tests -t . -v
```

Endpunkte:

- `GET /health`
- `POST /v1/weapons/generate`

Da das lokale Modell nur einen Auftrag gleichzeitig verarbeitet, erhalten parallele
Anfragen nach zehn Sekunden `503 engine_busy`. Der Aufrufer kann sie dadurch gezielt
spaeter wiederholen, statt unbegrenzt hinter einem feststehenden Auftrag zu warten.

Der Generierungsendpunkt akzeptiert den Vertrag aus
`docs/schemas/weapon-generation-request.schema.json` und liefert ein PNG. Anbieter,
Modell und Request-ID werden in versionierten HTTP-Headern zurueckgegeben.
