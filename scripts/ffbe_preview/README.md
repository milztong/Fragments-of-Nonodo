# FFBE reference preview pipeline

This development pipeline keeps the large source archive outside Unity.

- `build_catalog.py` indexes unit names and every available GIF animation into the
  compact catalogue stored below `Assets/StreamingAssets/FFBEPreview`.
- `extract_animation.py` decodes only the animation selected in the in-game browser.
- Decoded PNG frames are stored in Unity's local persistent-data cache, not in Assets.

Local setup from the repository root:

```powershell
python -m pip install --target .tools/ffbe-preview -r scripts/ffbe_preview/requirements.txt
python scripts/ffbe_preview/build_catalog.py ffbe_asset_dump-main.zip client/UnityClient/Assets/StreamingAssets/FFBEPreview/catalog.json
```

The FFBE graphics are internal visual and animation references. They must not be
treated as cleared release assets. Replace them with original or properly licensed
production art before publishing the game.
