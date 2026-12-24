# Character Reload - ACE Compatibility Patch

Lets **Character Reload Fix** (Nexus 3700, module `CharacterReload`) run alongside
**Advanced Character Editor** (Nexus 15650, module `AdvancedCharacterEditor`).

It contains no files from either mod. At startup it removes only Character Reload's
appearance-editor Harmony hooks (Harmony id `mod.CharacterReload.cnedwin`), so ACE owns the
face/body editor. Everything else Character Reload does keeps working.

What gets switched off in Character Reload:
- the "saved faces" panel on the appearance editor (BodyGeneratorView ctor/OnFinalize)
- its barber screen hooks (GauntletBarberScreen ctor/OnFrameTick); ACE does the same job
- slider label/value and voice-index hooks (FaceGenPropertyVM, FaceGenVM)
- its extended-key face marker (BodyGenerator.RefreshFace/SaveCurrentCharacter,
  GetBodyProperties, Hero.StaticBodyProperties, UpdatePlayerCharacterBodyProperties)
- its skins.xml "Smart Merge" (Module.CreateProcessedSkinsXMLForNative)
- HeroUtils.NormalizeAllCharactersAndHeroes / NormalizeHero and NormalizeBodyPropertiesBehavior
- its Native Morph Guard (NativeMemoryPatcher.Uninstall). Also set `"experemental_morph": 0`
  in `CharacterReload\config.json` to be safe.

Load order: Harmony, ..., CharacterReload, AdvancedCharacterEditor, then this patch.

Build: `dotnet build -c Release` in `src/`; output lands in `dist/CharacterReloadACEPatch`.
