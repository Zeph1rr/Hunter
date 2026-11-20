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

## What this repo is

- Unity **6000.6.8f1** project ("Hunter") created from the 2D cross-platform template. The MVP is feature-complete (M0–M6 done: gameplay, upgrades, boss, permanent tests, Windows build); `docs/Ru/Design/` holds the game design, `docs/Ru/plans/mvp.md` — the MVP plan, `docs/Ru/Implementation/` — what is actually implemented.
- The project is a git repository on branch `main` with a Unity `.gitignore` (generated folders, `Builds`, IDE files) and a `README.md`. There is still no CI, no CLI build/test scripts and no checked-in `.sln`/`.csproj`. Do not reach for npm/dotnet commands; compile, test and build by opening the project in the matching Unity editor.

## First steps

- Open the project root in Unity 6000.6.8f1. `ProjectSettings/ProjectVersion.txt` pins 6000.6.8f1; the editor is installed at `F:\Unity_versions\6000.6.8f1`.
- Play `Assets/Hunter/Scenes/MainMenu.unity`: it is the first enabled build scene. `Gameplay.unity` is the second. Add new scenes under `Assets/Hunter/Scenes` and register them in `ProjectSettings/EditorBuildSettings.asset` when they should ship.
- The main menu is a separate scene built from the `Assets/Hunter/Prefabs/UI/MainMenu.prefab` prefab: «Новая игра», «Загрузить игру», «Настройки» and «Выход». «Загрузить игру» is a stub with `interactable = false`; «Настройки» opens the built-in `SettingsPanel` (resolution, window mode, language stub, master/music/SFX volume) whose values `GameSettings` keeps in `PlayerPrefs`; «Выход» quits the player and stops Play Mode in the editor. The hunt's result screen has «Выйти в меню» next to «Заново»; that button stores `HuntState.MenuRequested`, `HuntSceneFlow` loads `MainMenu`, and `MainMenuController.Awake` clears the ECS world before the next game.
- There is no training dummy in the scene: before the hunt starts the arena holds only the player. In the editor and development builds `PresentationBootstrap` adds `RangeIndicatorOverlay` (attack/ability/collision rings, `F1` to toggle); the HUD shows health as `current/max`. Melee swings draw their real hit collider in every build through `MeleeAttackVisualSystem` (ECS buffer `MeleeAttackEffects`), a boss health bar appears at the bottom of the screen during boss waves, and after wave 1 a `BetweenWaves` screen asks the player to stay or leave before the upgrade cards. Every killed enemy drops resources (1 per ordinary enemy, 12 for the boss) and with a 5% chance also a red heal pickup that restores 15 health, capped at the player's maximum.
- Run tests from **Window > General > Test Runner**: `EditMode` (49 checks) and `PlayMode` (21 checks). Test assemblies are `Assets/Hunter/Tests/EditMode` (`Hunter.Tests.EditMode`, Editor-only) and `Assets/Hunter/Tests/PlayMode` (`Hunter.Tests.PlayMode`, all platforms); both are `autoReferenced: false` and gated by `UNITY_INCLUDE_TESTS`.
- Build the Windows player with **Hunter > Build > Windows** (`BuildCommands.BuildWindows`). Output goes to `Builds/Windows/Hunter.exe`; `Builds/` is outside `Assets`, so Unity does not import it. The development build is **Hunter > Build > Windows (Development)** (`BuildCommands.BuildWindowsDevelopment`), output `Builds/WindowsDev/Hunter.exe`.
- In the editor and development builds the start screen has a debug row (`Отладочный старт: волна N из M · улучшений: K`) with `−`/`+`; starting from wave N shows one upgrade-choice screen per skipped wave instead of granting random upgrades. The wave can also be passed from the command line: `Hunter.exe -hunter-start-wave 4`. Release builds never add `DebugStartWave`, so the row and the argument do nothing there.

## Toolchain quirks

- **New Input System only** (`activeInputHandler: 1`). Use `UnityEngine.InputSystem`; legacy `Input.*` is disabled.
- Enter Play Mode has **domain reload disabled**. Static fields and event subscriptions survive Play sessions; reset them explicitly.
- Linear color space; URP is configured with the 2D Renderer (`Assets/Settings/Renderer2D.asset`). Keep shaders/renderers 2D-compatible.
- Serialization is Force Text. Never hand-craft or hand-edit `.meta` GUIDs; Unity owns them. Avoid editing `Library/`, `Temp/`, `Logs/`, and `UserSettings/`.
- **Entities 6.6.0** comes as a built-in package with Unity 6.6 (`com.unity.entities` 6.6.0). Gameplay uses a custom 2D collision model; do not add `Entities Graphics` or `Unity Physics` for the MVP.
- Play Mode does not tick when the Editor window is unfocused (`Application.runInBackground` is false). Set `Application.runInBackground = true` before automated Play Mode checks.
- The Unity account has no Unity AI subscription, so `com.unity.ai.assistant` logs `Error reason is 'NoSubscription' ... (https://generators.ai.unity.com)` on every editor start (model list request from `ModelSelectorSuperProxyActions`). `Hunter.Editor`'s `EditorLogFilter` drops exactly those messages through a `Debug.unityLogger.logHandler` wrapper; toggle it with **Hunter > Diagnostics > Suppress Unity AI Subscription Errors**. Do not uninstall the package to get rid of the noise: Unity MCP goes through it.

## Unity MCP

- `opencode.json` configures the local `unity` MCP server through `%USERPROFILE%\.unity\relay\relay_win.exe --mcp --project-path F:\unity_projects\Hunter`.
- It requires the Unity Editor to be running with `com.unity.ai.assistant`; the bridge starts automatically. If tools stop responding, check **Edit > Project Settings > AI > Unity MCP Server** and approve the pending client.
- If the editor was started after OpenCode, the server may cache `failed: Request timed out` from the earlier attempt. Re-save `opencode.json` or run `/reload` to force MCP reload; it reconnects without restarting the app. Timeouts are raised in `opencode.json` (`startup`/`catalog` 60 s).
- The relay targets the Hunter project explicitly; update `opencode.json` if the project moves. `opencode mcp list` shows connection status.

## Layout and generated files

- `Assets/Hunter` is the working source folder for gameplay; `Assets/Hunter/Scenes/MainMenu.unity` is the first scene, `Gameplay.unity` the second. `Assets/Settings` contains URP and input-action assets; `Assets/Welcome` is template welcome content.
- Ignore `Library/`, `Temp/`, `Logs/`, and `UserSettings/` when searching. `Library/PackageCache` contains third-party package content and will swamp results.
- Gameplay code is split into asmdefs: `Assets/Hunter/Scripts/Core` (`Hunter.Core`), `Scripts/Gameplay` (`Hunter.Gameplay`), `Scripts/Presentation` (`Hunter.Presentation`), `Scripts/Editor` (`Hunter.Editor`, Editor-only build commands and the Unity AI log filter). Tests live in `Assets/Hunter/Tests`. Scenes, prefabs, input, art and config live under `Assets/Hunter`. `ViewPrefabRegistry.asset` maps `ViewId` to view prefabs; the HUD is a uGUI `HUD` object in `Gameplay.unity`, the hunt screens live in `Prefabs/UI/Gameplay` and are instantiated by `HuntScreenSystem` from `HuntScreenPrefabRegistry.asset`, and the main menu is the `Prefabs/UI/MainMenu.prefab` instance wired by `MainMenuController`.

## Design source of truth

- `docs/Ru/Design/GameDesignDocument.md` is the hub (Russian). Wiki links such as `[[Combat]]` point to sibling docs: `Building`, `Character`, `Combat`, `Enemy`, and `SpecialEnemy`.
- Implemented mechanics should match these docs; update the relevant design doc when changing rules or constants.

## Implementation documentation

- `docs/Ru/Implementation/README.md` is the hub for implementation docs (Russian only): `Architecture`, `ECS`, `Presentation`, `Milestones`.
- Update these docs in the same change as the code: components/systems in `ECS`, presentation/assets in `Presentation`, completed stages and verification results in `Milestones`.
- Design docs describe rules; implementation docs describe actual classes, systems, scene wiring, and limitations.
