# AGENTS.md

## Правила проекта (обязательно)

- Общение с пользователем — только на русском языке.
- Все комментарии в коде — на русском.
- Именование в C#:
  - приватные поля — `_camelCase`;
  - классы, методы, события и публичные поля — `PascalCase`;
  - локальные переменные и аргументы методов — `camelCase`;
  - обработчики событий — `OnCamelCase`.
- Не создавай публичные поля только ради отображения в инспекторе: используй `private` + `[SerializeField]`.
- Никаких магических строк и чисел: выноси их в именованные константы, поля или `enum`.
- У каждого файла с кодом должен быть `namespace`; для кода в `Assets/Hunter` используй корневой namespace `Hunter`.
- Ничего не коммитить и уж тем более не пушить без спроса. Разрешение можно запрашивать самому, когда задача по коду и проверкам завершена: показать список изменений и текст сообщения коммита. Правки остаются в рабочем дереве, пока пользователь явно не разрешит закоммитить или запушить.
- При любой неточности в требованиях, противоречии с документацией или возникшем по ходу задачи вопросе — спрашивай пользователя напрямую, не додумывая и не выбирая молча. Если вариантов несколько, перечисляй их списком с рекомендацией и кратким пояснением.

## What this repo is

- Unity **6000.6.8f1** project ("Hunter") created from the 2D cross-platform template. The MVP is feature-complete (M0–M6.10 done: gameplay, upgrades, boss, menu, localization, settings file, permanent tests, Windows build). The tribe hub is in progress: stage 1 (run progress, save format, name/load windows, scene transitions) is done and documented as M7.1 in `docs/Ru/Implementation/Milestones.md`; the plan lives in `docs/Ru/plans/hub.md`. `docs/Ru/Design/` holds the game design, `docs/Ru/plans/mvp.md` — the MVP plan, `docs/Ru/Implementation/` — what is actually implemented.
- The project is a git repository on branch `main` with a Unity `.gitignore` (generated folders, `Builds`, IDE files) and a `README.md`. There is still no CI, no CLI build/test scripts and no checked-in `.sln`/`.csproj`. Do not reach for npm/dotnet commands; compile, test and build by opening the project in the matching Unity editor.

## First steps

- Open the project root in Unity 6000.6.8f1. `ProjectSettings/ProjectVersion.txt` pins 6000.6.8f1; the editor is installed at `F:\Unity_versions\6000.6.8f1`.
- Play `Assets/Hunter/Scenes/MainMenu.unity`: it is the first enabled build scene. `Gameplay.unity` is the second, `Tribe.unity` the third. Add new scenes under `Assets/Hunter/Scenes` and register them in `ProjectSettings/EditorBuildSettings.asset` when they should ship.
- The main menu is a separate scene built from the `Assets/Hunter/Prefabs/UI/MainMenu.prefab` prefab: «Новая игра», «Загрузить игру», «Настройки» and «Выход». «Новая игра» opens the `CharacterNameScreen` prefab, validates the name (1–16 characters, unique among saves) and starts the first hunt; «Загрузить игру» is active when at least one intact save exists, opens the four-slot `LoadGameScreen` and loads the chosen run into `Tribe`. Both windows are instantiated disabled by `MainMenuController.Awake`. «Настройки» opens the built-in `SettingsPanel` (resolution, window mode, language, master/music/SFX volume) whose values `GameSettings` keeps in `persistentDataPath/Saves/settings.json` through the `Zeph1rrGameBase` package. The language list is built from `Assets/Hunter/Resources/translations.json` (`ru`/`en`); the default is the system language or English when unsupported, and changing it retranslates already drawn labels immediately. «Выход» quits the player and stops Play Mode in the editor. The hunt's result screen has a single «В племя» button; it stores `HuntState.TribeRequested`, `HuntSceneFlow` loads `Tribe`, and the next hunt clears the previous hunt's entities through `HuntWorldCleaner` while the run entity survives.
- `Tribe.unity` is the settlement: `Tribe.prefab` shows the hunter's name from `RunProgress`, the settlement art (`Images/UI/Tribe/camp_base_empty_1.1.png`) and label-less building buttons placed on that art (Ворота поселения, Ворота в скале, Большой костёр, Шатёр охотника, а после открытия и постройки — Шатёр вождя, Шатёр жрицы, Шатёр шамана, Псарни), plus a modal building card. Each button is a single `Image` sprite slot; its position and size are set in the editor, so the artist rearranges buildings without code changes. Clicking a building fills the card; Esc and «Закрыть» close it. Ворота поселения shows the next hunt number and unspent resources and loads `Gameplay`; Ворота в скале saves through `RunSession.TrySaveCurrentRun()` and loads `MainMenu`, showing `tribe.card.save_failed` and staying in the tribe on failure. Шатёр вождя unlocks after two completed hunts and leads a five-step story chain with rewards (build 1 project — 30 supplies, win a hunt — 4 relics, build 2 projects — 40 supplies, win another hunt — 6 relics, build all 3 projects — 80 supplies), one project per hunt; Шатёр жрицы sells permanent upgrades (health, move speed, attack speed, armor) for 20 + 10 × level supplies; Шатёр охотника shows hunts, victories, defeats, enemies and bosses killed, and relics collected. Вождь, жрица and охотник write the run through `RunSession.TrySaveCurrentRun()` after every purchase, build or claimed reward. Костёр, шаман and псарни are placeholders. Buildings, card keys and rows live in `TribeBuildingCatalog`/`TribeBuildingButton`/`TribeCardRow`; rules are in `Core/Progress/TribeBuildingRules`, `PriestessUpgradeRules` and `TribeQuestRules` (`TribeQuestCatalog` holds the chain).
- There is no training dummy in the scene: before the hunt starts the arena holds only the player. In the editor and development builds `PresentationBootstrap` adds `RangeIndicatorOverlay` (attack/ability/collision rings, `F1` to toggle); the HUD shows health as `current/max`. Melee swings draw their real hit collider in every build through `MeleeAttackVisualSystem` (ECS buffer `MeleeAttackEffects`), a boss health bar appears at the bottom of the screen during boss waves, and after wave 1 a `BetweenWaves` screen asks the player to stay or leave before the upgrade cards. Every killed enemy drops supplies (1 per ordinary enemy, 10 for the boss) and the boss also drops 2 relics; with a 5% chance an enemy also leaves a red heal pickup that restores 15 health, capped at the player's maximum. The status line and the result screen show both resources (`Припасы`, `Реликвии`).
- Run tests from **Window > General > Test Runner**: `EditMode` (91 checks) and `PlayMode` (25 checks). Test assemblies are `Assets/Hunter/Tests/EditMode` (`Hunter.Tests.EditMode`, Editor-only) and `Assets/Hunter/Tests/PlayMode` (`Hunter.Tests.PlayMode`, all platforms); both are `autoReferenced: false` and gated by `UNITY_INCLUDE_TESTS`. With the `unity` pipeline CLI, PlayMode must run asynchronously: `unity command test run --mode PlayMode --async-tests`, then poll `unity command test status`; a synchronous PlayMode run returns an empty summary because entering play mode drops the request.
- Build the Windows player with **Hunter > Build > Windows** (`BuildCommands.BuildWindows`). Output goes to `Builds/Windows/Hunter.exe`; `Builds/` is outside `Assets`, so Unity does not import it. The development build is **Hunter > Build > Windows (Development)** (`BuildCommands.BuildWindowsDevelopment`), output `Builds/WindowsDev/Hunter.exe`.
- In the editor and development builds the start screen has a debug row (`Отладочный старт: волна N из M · улучшений: K`) with `−`/`+`; starting from wave N shows one upgrade-choice screen per skipped wave instead of granting random upgrades. The wave can also be passed from the command line: `Hunter.exe -hunter-start-wave 4`. Release builds never add `DebugStartWave`, so the row and the argument do nothing there.

## Toolchain quirks

- **New Input System only** (`activeInputHandler: 1`). Use `UnityEngine.InputSystem`; legacy `Input.*` is disabled.
- Enter Play Mode has **domain reload disabled**. Static fields and event subscriptions survive Play sessions; reset them explicitly.
- Linear color space; URP is configured with the 2D Renderer (`Assets/Settings/Renderer2D.asset`). Keep shaders/renderers 2D-compatible.
- Serialization is Force Text. Never hand-craft or hand-edit `.meta` GUIDs; Unity owns them. Avoid editing `Library/`, `Temp/`, `Logs/`, and `UserSettings/`.
- **Entities 6.6.0** comes as a built-in package with Unity 6.6 (`com.unity.entities` 6.6.0). Gameplay uses a custom 2D collision model; do not add `Entities Graphics` or `Unity Physics` for the MVP.
- `com.zeph1rr.zeph1rrgamebase` is a git package pinned to commit `4f1c69a86f83dbfd15f61cae90fed09cd8fda8a3` and resolved over SSH (`git@github.com:Zeph1rr/Zeph1rrGameBase.git`). The first import needs GitHub SSH access; afterwards UPM uses `Library/PackageCache`. Do not remove the pin: the library is the only file-save backend for `GameSettings`.
- Play Mode does not tick when the Editor window is unfocused (`Application.runInBackground` is false). Set `Application.runInBackground = true` before automated Play Mode checks.
- The Unity account has no Unity AI subscription, so `com.unity.ai.assistant` logs `Error reason is 'NoSubscription' ... (https://generators.ai.unity.com)` on every editor start (model list request from `ModelSelectorSuperProxyActions`). `Hunter.Editor`'s `EditorLogFilter` drops exactly those messages through a `Debug.unityLogger.logHandler` wrapper; toggle it with **Hunter > Diagnostics > Suppress Unity AI Subscription Errors**. Do not uninstall the package to get rid of the noise: Unity MCP goes through it.

## Unity MCP

- `opencode.json` configures the local `unity` MCP server through `%USERPROFILE%\.unity\relay\relay_win.exe --mcp --project-path F:\unity_projects\Hunter`.
- It requires the Unity Editor to be running with `com.unity.ai.assistant`; the bridge starts automatically. If tools stop responding, check **Edit > Project Settings > AI > Unity MCP Server** and approve the pending client.
- If the editor was started after OpenCode, the server may cache `failed: Request timed out` from the earlier attempt. Re-save `opencode.json` or run `/reload` to force MCP reload; it reconnects without restarting the app. Timeouts are raised in `opencode.json` (`startup`/`catalog` 60 s).
- The relay targets the Hunter project explicitly; update `opencode.json` if the project moves. `opencode mcp list` shows connection status.

## Layout and generated files

- `Assets/Hunter` is the working source folder for gameplay; `Assets/Hunter/Scenes/MainMenu.unity` is the first scene, `Gameplay.unity` the second, `Tribe.unity` the third. `Assets/Settings` contains URP and input-action assets; `Assets/Welcome` is template welcome content.
- Ignore `Library/`, `Temp/`, `Logs/`, and `UserSettings/` when searching. `Library/PackageCache` contains third-party package content and will swamp results.
- Gameplay code is split into asmdefs: `Assets/Hunter/Scripts/Core` (`Hunter.Core`, including `Localization/` with `LocalizationTable`/`LocalizationService` and `Progress/` with `RunRules`/`RunSaveFormat`/`RunSaveStorage`), `Scripts/Gameplay` (`Hunter.Gameplay`), `Scripts/Presentation` (`Hunter.Presentation`, including `Menu/GameSettings.cs`, `Menu/GameSettingsData.cs`, `Progress/RunSession.cs`, `Progress/RunSaveSystem.cs` and `UI/Localization/LocalizedText.cs`), `Scripts/Editor` (`Hunter.Editor`, Editor-only build commands and the Unity AI log filter). Tests live in `Assets/Hunter/Tests`. Scenes, prefabs, input, art and config live under `Assets/Hunter`. `Resources/translations.json` is the only source of UI strings (`ru`/`en`); user settings are written to `persistentDataPath/Saves/settings.json` through `com.zeph1rr.zeph1rrgamebase` (pinned in `Packages/manifest.json`), while run saves are separate extension-less binary files in the same `Saves` folder named with Base64url of the character name. `ViewPrefabRegistry.asset` maps `ViewId` to view prefabs; the HUD is a uGUI `HUD` object in `Gameplay.unity`, the hunt screens live in `Prefabs/UI/Gameplay` and are instantiated by `HuntScreenSystem` from `HuntScreenPrefabRegistry.asset`, the main menu is the `Prefabs/UI/MainMenu.prefab` instance wired by `MainMenuController`, and the tribe is the `Prefabs/UI/Tribe.prefab` instance in `Tribe.unity` wired by `TribeController`.

## Design source of truth

- `docs/Ru/Design/GameDesignDocument.md` is the hub (Russian). Wiki links such as `[[Combat]]` point to sibling docs: `Building`, `Character`, `Combat`, `Enemy`, and `SpecialEnemy`.
- Implemented mechanics should match these docs; update the relevant design doc when changing rules or constants.

## Implementation documentation

- `docs/Ru/Implementation/README.md` is the hub for implementation docs (Russian only): `Architecture`, `ECS`, `Presentation`, `Milestones`.
- Update these docs in the same change as the code: components/systems in `ECS`, presentation/assets in `Presentation`, completed stages and verification results in `Milestones`.
- Design docs describe rules; implementation docs describe actual classes, systems, scene wiring, and limitations.
