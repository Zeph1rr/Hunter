# Архитектура

Версия: v0.9  
Обновлено: 26.11.2026

---

## 1. Общая схема

Игра построена на гибридной схеме:

- **ECS** хранит игровое состояние и выполняет симуляцию.
- **GameObject-слой** только отображает состояние ECS и принимает ввод.
- **UI** читает ECS и не управляет симуляцией напрямую.

```
Input System
     |
     v
InputBridge (MonoBehaviour)
     |
     v
PlayerInput (ECS singleton-компонент)
     |
     v
SimulationSystemGroup
  PlayerMovementSystem
  PlayerAttackSystem
  EnemyAiSystem
  SprinterAiSystem
  BossAiSystem
  EnemyMovementSystem
  EnemySeparationSystem
  ProjectileSystem
  DamageSystem
  BossPhaseSystem
  HitFlashSystem
  RespawnSystem
  DeathSystem
  PickupSystem
     |
     v
ViewSyncSystem (PresentationSystemGroup)
MeleeAttackVisualSystem (PresentationSystemGroup)
     |
     v
GameObject + SpriteRenderer
     |
     v
HudController (uGUI: здоровье игрока, способность, полоса босса)
```

---

## 2. Сборки

Код разделён на три runtime-asmdef; отдельно идут редакторская сборка и тесты:

| Сборка | Папка | Назначение | Зависимости |
|---|---|---|---|
| `Hunter.Core` | `Assets/Hunter/Scripts/Core` | Константы, enum-ы, чистые формулы, разбор и выбор языка интерфейса, правила и бинарный формат сохранения забега (`Progress/`) | Нет |
| `Hunter.Gameplay` | `Assets/Hunter/Scripts/Gameplay` | ECS-компоненты, системы, bootstrap | Core, Entities, Burst, Collections, Mathematics, Transforms |
| `Hunter.Presentation` | `Assets/Hunter/Scripts/Presentation` | Ввод, view, HUD, экраны, настройки, сейв и поселение | Core, Gameplay, Entities, Input System, Mathematics, Transforms, uGUI, Zeph1rrGameBase |
| `Hunter.Editor` | `Assets/Hunter/Scripts/Editor` | Только редактор: меню `Hunter/Build/Windows`, фильтр шума Unity AI | Core, Presentation |
| `Hunter.Tests.EditMode` | `Assets/Hunter/Tests/EditMode` | EditMode-тесты формул, каталога, переводов и префабов, только Editor | Core, Gameplay, Test Runner |
| `Hunter.Tests.PlayMode` | `Assets/Hunter/Tests/PlayMode` | PlayMode-тесты систем на изолированном `World` и локализации UI | Core, Gameplay, Presentation, Entities, Burst, Collections, Mathematics, Transforms, Test Runner |

Тестовые сборки имеют `autoReferenced: false` и включаются только при `UNITY_INCLUDE_TESTS`; runtime-код на них не ссылается. `Hunter.Editor` тоже не входит в игровую сборку.

Направление зависимостей строгое:

```
Hunter.Presentation -> Hunter.Gameplay -> Hunter.Core
Hunter.Presentation -> Zeph1rrGameBase (сохранение настроек в файл)
```

Gameplay **не знает** о Presentation. Поэтому создание сущностей и подключение view разделены на два bootstrap-а. Локализация интерфейса живёт в `Hunter.Core` (разбор `translations.json` и выбор языка) и в `Hunter.Presentation` (компонент подписи `LocalizedText`), поэтому и gameplay-тесты, и EditMode-тесты могут проверить таблицу переводов без сцены.

---

## 3. Bootstrap и порядок запуска

### 3.1 `GameplayBootstrap`

Файл: `Assets/Hunter/Scripts/Gameplay/Bootstrap/GameplayBootstrap.cs`  
Атрибут: `[DefaultExecutionOrder(-100)]`

Создаёт стартовое состояние мира:

- сущность `ArenaBounds` с половиной размеров арены;
- сущность-синглтон с буфером `DamageRequests`;
- сущность-синглтон с буфером `MeleeAttackEffects` для показа коллайдеров ближних ударов;
- сущность-синглтон `ResourceWallet` для собранных ресурсов;
- сущность `HuntState` + `HuntWaveState` + буфер `SpawnQueue`;
- в редакторе и development-сборках — компонент `DebugStartWave` на сущности охоты: номер волны берётся из аргумента `-hunter-start-wave N`, а на стартовом экране его можно менять кнопками `−`/`+`;
- сущность игрока со всеми боевыми компонентами; стартовые здоровье, скорость, кулдаун атаки и броня складываются с постоянными улучшениями Шатра жрицы (`RunUpgradeLevelElement` → `PriestessUpgradeRules.Apply`), без сущности забега бонусов нет;
- передача `EnemyCatalog` в `EnemySpawnSystem`: волновых врагов создаёт он, а не bootstrap.

Все стартовые значения задаются через `[SerializeField]`, значения по умолчанию берутся из `Hunter.Core`.

### 3.2 `PresentationBootstrap`

Файл: `Assets/Hunter/Scripts/Presentation/Bootstrap/PresentationBootstrap.cs`  
Атрибут: `[DefaultExecutionOrder(-50)]`

Передаёт `ViewSyncSystem`:

- `ViewPrefabRegistry` — реестр prefab-ов;
- `Transform` корневого объекта `Views`.

Сам ничего не создаёт в ECS. В редакторе и development-сборках дополнительно добавляет на объект `Gameplay` отладочный `RangeIndicatorOverlay`.

### 3.3 `InputBridge`

Файл: `Assets/Hunter/Scripts/Presentation/Input/InputBridge.cs`  
Атрибут: `[DefaultExecutionOrder(100)]`

Читает новый Input System и раз в кадр записывает `PlayerInput` в сущность игрока. Подробнее — [[Presentation]].

### 3.4 Почему два bootstrap-а

`GameplayBootstrap` находится в `Hunter.Gameplay` и не может ссылаться на `Hunter.Presentation`. Если бы он создавал `ViewSyncSystem`, возникла бы циклическая зависимость сборок. Поэтому:

- Gameplay создаёт данные;
- Presentation подключает визуализацию.

---

## 4. Структура сцен

### 4.1 Главное меню

Сцена: `Assets/Hunter/Scenes/MainMenu.unity`

| Объект | Компоненты | Назначение |
|---|---|---|
| `Main Camera` | `Camera`, `AudioListener` | Ортографическая камера, фон меню |
| `MainMenu` | `Canvas`, `CanvasScaler`, `GraphicRaycaster`, `MainMenuController` | Префаб `Prefabs/UI/MainMenu.prefab`: заголовок, четыре кнопки и окно настроек |
| `EventSystem` | `EventSystem`, `InputSystemUIInputModule` | Клики и навигация uGUI; действия берутся из `Assets/Settings/InputSystem_Actions.inputactions` |

Кнопки меню: «Новая игра» открывает окно имени персонажа (`Prefabs/UI/CharacterNameScreen.prefab`), «Загрузить игру» — окно четырёх слотов (`Prefabs/UI/LoadGameScreen.prefab`), «Настройки» открывает окно `SettingsPanel`, «Выход» закрывает игру (в редакторе останавливает Play Mode). Оба окна — отдельные префабы, которые `MainMenuController` создаёт в `Awake` выключенными. Вёрстка меню хранится в префабе, `MainMenuController` только подписывается на кнопки. Настройки (громкости, разрешение, режим окна и язык) читаются до загрузки сцены из файла `persistentDataPath/Saves/settings.json` через `Zeph1rrGameBase`; язык интерфейса сразу применяется к подписям `LocalizedText` из `Resources/translations.json`.

«Загрузить игру» активна, только если хотя бы один слот читается: окно показывает имя персонажа, номер охоты и время сохранения, а повреждённый файл помечает явно. Подтверждённое имя из окна имени создаёт новый забег в первом свободном слоте; если заняты все четыре, окно загрузки открывается в режиме замены и просит выбрать слот. Первая охота после этого начинается сразу, без Племени.

### 4.2 Охота

Сцена: `Assets/Hunter/Scenes/Gameplay.unity`

| Объект | Компоненты | Назначение |
|---|---|---|
| `Main Camera` | `Camera` | Ортографическая камера, size 7, фон тёмно-зелёный |
| `Ground` | `SpriteRenderer` (Tiled) | Земля 24×14 |
| `Gameplay` | `GameplayBootstrap`, `PresentationBootstrap`, `InputBridge`, `HuntSceneFlow` | Точка сборки мира, presentation и загрузки главного меню |
| `Gameplay/Views` | `Transform` | Корень создаваемых view-объектов |
| `HUD` | `Canvas`, `CanvasScaler`, `GraphicRaycaster`, `HudController` | Полосы здоровья и способности, текст здоровья `current/max`, полоса босса (создаётся в рантайме) |

`HUD` — Screen Space Overlay, масштабируется от 1920×1080.

Итоговый экран охоты ведёт в Племя кнопкой «В племя»: `HuntStateSystem` переносит добычу в прогресс забега, `RunSaveSystem` пишет сейв, а `HuntSceneFlow` загружает `Tribe`. Файл `HuntResultScreen.prefab` содержит одну кнопку вместо прежних «Заново» и «Выйти в меню».

### 4.3 Племя

Сцена: `Assets/Hunter/Scenes/Tribe.unity`

| Объект | Компоненты | Назначение |
|---|---|---|
| `Main Camera` | `Camera`, `AudioListener` | Ортографическая камера, тёмный фон поселения |
| `Tribe` | `Canvas`, `CanvasScaler`, `GraphicRaycaster`, `TribeController` | Префаб `Prefabs/UI/Tribe.prefab`: фон-слот, заголовок, имя охотника, восемь кнопок зданий и модальная карточка здания |
| `EventSystem` | `EventSystem`, `InputSystemUIInputModule` | Клики и навигация uGUI |

Сцена создана копированием `MainMenu.unity`, поэтому камера и `EventSystem` совпадают с меню. `TribeController` читает имя и прогресс из ECS-сущности забега через `RunStateFactory.CreateSnapshot`. На фоне поселения стоят кнопки-здания: каждая — один Image-слот под спрайт здания без подписи и панели. Ворота поселения загружают `Gameplay`, Ворота в скале вызывают `RunSession.TrySaveCurrentRun()` и при успехе грузят `MainMenu`; Шатёр охотника показывает статистику и трофеи, Большой костёр — событие, ожидающее ответа. Клик по зданию открывает карточку; Esc и кнопка «Закрыть» её закрывают. Фон — `Images/UI/Tribe/camp_base_empty_1.1.png`, здания — спрайты из `Images/UI/Tribe` (`wall_door`, `cliff_door`, `firepit_border`, `huts/hut1`, `chief_hut`, `priest_hut`, `shaman_hut`, `wolf_hut`); спрайты, положение и размер меняются в редакторе без правки кода. Над костром лежит дочерний `EventIndicator` с плейсхолдер-спрайтом `campfire_event.png`: `TribeController` включает его, пока событие ждёт ответа.

Шатёр вождя, Шатёр жрицы, Шатёр охотника и Большой костёр наполняют карточку списком строк: `TribeController` создаёт копии неактивного `TribeCardRow` из префаба, поэтому высота и порядок строк не зависят от координат в коде. Шатёр вождя показывает текущее задание сюжетной цепочки, строку получения награды и доступные проекты (жрица, шаман, псарни); один проект разрешён за охоту. Шатёр жрицы показывает четыре постоянных улучшения с ценой следующего уровня. Шатёр охотника показывает счётчики охот, побед, поражений, убитых врагов, боссов и собранных Реликвий. Большой костёр показывает описание события и варианты ответа, а в состоянии — ресурсы и активный бафф. Покупка, постройка, награда и ответ на событие списывают или начисляют ресурсы в ECS, пишут сейв через `RunSession.TrySaveCurrentRun()` и сразу перерисовывают сцену, поэтому новое здание появляется на фоне без перезагрузки.

Шатёр шамана и Псарни после постройки показывают заглушку до следующих пунктов этапа 5. Действия и ключи зданий собраны в `Presentation/Tribe/TribeBuildingCatalog.cs`, правила открытия и цены — в `Core/Progress/TribeBuildingRules.cs`, улучшения жрицы — в `Core/Progress/PriestessUpgradeRules.cs` и `PriestessUpgradeCatalog.cs`, задания вождя — в `TribeQuestRules.cs` и `TribeQuestCatalog.cs`, события костра и баффы — в `CampfireEventRules.cs`, `CampfireEventCatalog.cs` и `CampfireBuffRules.cs`. Ссылки кнопки хранит `Presentation/Tribe/TribeBuildingButton.cs`, строку карточки — `TribeCardRow.cs`.

Сцены зарегистрированы в `ProjectSettings/EditorBuildSettings.asset`: `MainMenu` открывается первой, `Gameplay` — второй, `Tribe` — третьей.

---

## 5. Правила реализации

### 5.1 Владение состоянием

- Игровое состояние меняется только в ECS-системах.
- Presentation-слой читает ECS, но не изменяет компоненты.
- UI не вызывает игровые методы напрямую.
- Смену сцены выполняет MonoBehaviour (`HuntSceneFlow`, `MainMenuController`), а не ECS-система.

### 5.2 Структурные изменения

- Добавление и удаление компонентов выполняется через `EntityCommandBuffer`.
- Внутри итерации запроса нельзя уничтожать сущности напрямую.
- Урон сначала складывается в буфер `DamageRequests`, затем применяется `DamageSystem`.
- События ближних ударов складываются в буфер `MeleeAttackEffects`; боевые системы не создают эффекты напрямую, их показывает presentation-слой.

### 5.3 Конфигурация

- Числа по умолчанию хранятся в `Hunter.Core` (`BerserkDefaults`, `SnowBeastDefaults`, `NorthernShooterDefaults`, `SprinterDefaults`, `BossDefaults`, `ProjectileDefaults`, `PickupDefaults`, `MeleeEffectDefaults`, `CombatConstants`, `HuntDefaults`, `WaveRuleDefaults`).
- Состав врагов задаётся каталогом `EnemyCatalog` (`ScriptableObject`); если ассет не назначен, используется встроенный каталог `EnemyCatalog.CreateDefault()`.
- Значения, которые должны настраиваться в редакторе, дублируются в `[SerializeField]` у `GameplayBootstrap`.
- Тексты интерфейса хранятся только в `Assets/Hunter/Resources/translations.json`; код и префабы ссылаются на них по ключам. Пользовательские настройки хранятся в файле `persistentDataPath/Saves/settings.json` (`GameSettingsData`), а не в `PlayerPrefs`.
- Прогресс забега живёт в ECS-сущности с `RunStateTag` (`RunProgress`, `RunStatistics`, `RunQuest`, `RunCampfire`, буферы зданий и улучшений) и пишется в отдельный бинарный файл `persistentDataPath/Saves/<Base64url имени>` без расширения. Формат и правила — `Hunter.Core.Progress` (`RunSaveFormat`, `RunSaveStorage`, `RunRules`); текущая версия формата 5, версии 1–4 читаются с нулевыми трофеями, первым заданием вождя, без события костра и без «Позора племени». Файл настроек этим форматом не затрагивается, а файлы с расширением (`settings.json`, `*.tmp`) при чтении слотов пропускаются.
- Добыча охоты — два ресурса в `ResourceWallet`: Припасы (`Value`) и Реликвии (`RelicValue`). В прогресс забега они переносятся при завершении охоты.
- Игровые правила и баланс фиксируются в `docs/Ru/Design/`.

### 5.4 Authoring

- `SubScene` и baking не используются.
- Стартовые сущности создаются `GameplayBootstrap` через `EntityManager`.
- Снаряды и предметы создаются в рантайме через `EntityCommandBuffer` (`ProjectileFactory` из `EnemyAiSystem`/`BossAiSystem`, `DeathSystem`).
- Волновых врагов создаёт `EnemySpawnSystem` после того, как `WaveSpawnSystem` заполнил очередь волны.

### 5.5 Производительность

- Горячие системы помечены `[BurstCompile]` и работают через `SystemAPI.Query`.
- В кадре не должно быть устойчивых managed-аллокаций.
- Presentation переиспользует GameObject-ы через пул.
- Для 150 сущностей допускаются прямые O(n²) проверки; пространственный хеш добавляется только после профилирования.

---

## 6. Карта файлов

```
Assets/Hunter/
  Art/Placeholder/
    Ground_Tile.png
    Player_Berserker.png
    Enemy_TrainingDummy.png
  Config/
    ViewPrefabRegistry.asset
    HuntScreenPrefabRegistry.asset
  Input/
    HunterInputActions.inputactions
  Resources/
    translations.json
  Prefabs/Views/
    Player_Berserker.prefab
    TrainingDummy.prefab
  Prefabs/UI/
    MainMenu.prefab
    CharacterNameScreen.prefab
    LoadGameScreen.prefab
    Tribe.prefab
    Gameplay/
      HuntStartScreen.prefab
      HuntResultScreen.prefab
      HuntUpgradeScreen.prefab
      HuntUpgradeCard.prefab
      HuntDecisionScreen.prefab
      HuntStatus.prefab
  Scenes/
    MainMenu.unity
    Gameplay.unity
    Tribe.unity
  Scripts/
    Core/
      GameplayConstants.cs
      CombatConstants.cs
      CombatEnums.cs
      CombatMath.cs
      EnemyDefinition.cs
      EnemyCatalog.cs
      HuntEnums.cs
      HuntConstants.cs
      SceneNames.cs
      WaveGenerator.cs
      ViewIds.cs
      UpgradeCatalog.cs
      UpgradeDefinition.cs
      Progress/
        BuildingId.cs
        RunRules.cs
        RunSnapshot.cs
        RunSaveFormat.cs
        RunSaveSlot.cs
        RunSaveStorage.cs
        TribeBuildingRules.cs
        PriestessUpgradeRules.cs
        PriestessUpgradeCatalog.cs
      Localization/
        LocalizationData.cs
        LocalizationTable.cs
        LocalizationService.cs
    Gameplay/
      Bootstrap/GameplayBootstrap.cs
      Bootstrap/DebugStartWaveArgument.cs
      Bootstrap/HuntWorldCleaner.cs
      Bootstrap/RunStateFactory.cs
      Components/
        ArenaComponents.cs
        CombatComponents.cs
        DebugComponents.cs
        EnemyComponents.cs
        HealthComponents.cs
        HuntComponents.cs
        PickupComponents.cs
        PlayerComponents.cs
        ProjectileComponents.cs
        RunComponents.cs
        ViewComponents.cs
      Spawning/EnemyFactory.cs
      Effects/MeleeEffectBuffer.cs
      Systems/
        HuntStateSystem.cs
        WaveSpawnSystem.cs
        EnemySpawnSystem.cs
        PlayerMovementSystem.cs
        PlayerAttackSystem.cs
        EnemyAiSystem.cs
        SprinterAiSystem.cs
        BossAiSystem.cs
        BossPhaseSystem.cs
        EnemyMovementSystem.cs
        EnemySeparationSystem.cs
        ProjectileSystem.cs
        DamageSystem.cs
        HitFlashSystem.cs
        RespawnSystem.cs
        DeathSystem.cs
        PickupSystem.cs
        WaveClearSystem.cs
    Presentation/
      Bootstrap/PresentationBootstrap.cs
      Diagnostics/HuntLogSystem.cs
      Diagnostics/RangeIndicatorOverlay.cs
      Diagnostics/WalletLogSystem.cs
      Input/InputBridge.cs
      Menu/CharacterNameScreenController.cs
      Menu/HuntSceneFlow.cs
      Menu/LoadGameScreenController.cs
      Menu/LoadSlotCardView.cs
      Menu/MainMenuController.cs
      Menu/GameSettings.cs
      Menu/GameSettingsData.cs
      Menu/SettingsPanelController.cs
      Progress/RunSaveSystem.cs
      Progress/RunSession.cs
      Tribe/TribeBuildingButton.cs
      Tribe/TribeBuildingCatalog.cs
      Tribe/TribeCardRow.cs
      Tribe/TribeController.cs
      UI/HudController.cs
      UI/HuntScreenSystem.cs
      UI/HuntScreenPrefabRegistry.cs
      UI/Localization/LocalizedText.cs
      UI/Screens/HuntButtonView.cs
      UI/Screens/HuntDecisionScreenView.cs
      UI/Screens/HuntResultScreenView.cs
      UI/Screens/HuntStartScreenView.cs
      UI/Screens/HuntStatusView.cs
      UI/Screens/HuntUpgradeCardView.cs
      UI/Screens/HuntUpgradeScreenView.cs
      Views/MeleeAttackVisualSystem.cs
      Views/ViewPrefabRegistry.cs
      Views/ViewSyncSystem.cs
    Editor/
      BuildCommands.cs
      EditorLogFilter.cs
```

Пакет сохранения `com.zeph1rr.zeph1rrgamebase` подключён в `Packages/manifest.json` по HTTPS с пином на коммит и живёт в `Library/PackageCache`; его сборка `Zeph1rrGameBase` доступна только `Hunter.Presentation`.

Подробности по ECS — [[ECS]], по визуализации — [[Presentation]].
