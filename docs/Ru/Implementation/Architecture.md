# Архитектура

Версия: v0.8  
Обновлено: 22.11.2026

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
| `Hunter.Core` | `Assets/Hunter/Scripts/Core` | Константы, enum-ы, чистые формулы, разбор и выбор языка интерфейса | Нет |
| `Hunter.Gameplay` | `Assets/Hunter/Scripts/Gameplay` | ECS-компоненты, системы, bootstrap | Core, Entities, Burst, Collections, Mathematics, Transforms |
| `Hunter.Presentation` | `Assets/Hunter/Scripts/Presentation` | Ввод, view, HUD, экраны, настройки | Core, Gameplay, Entities, Input System, Mathematics, Transforms, uGUI, Zeph1rrGameBase |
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
- сущность игрока со всеми боевыми компонентами;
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

Кнопки меню: «Новая игра» загружает `Gameplay`, «Настройки» открывает окно `SettingsPanel`, «Выход» закрывает игру (в редакторе останавливает Play Mode); «Загрузить игру» — заглушка с `interactable = false`. Вёрстка меню хранится в префабе, `MainMenuController` только подписывается на кнопки. Настройки (громкости, разрешение, режим окна и язык) читаются до загрузки сцены из файла `persistentDataPath/Saves/settings.json` через `Zeph1rrGameBase`; язык интерфейса сразу применяется к подписям `LocalizedText` из `Resources/translations.json`.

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

Сцены зарегистрированы в `ProjectSettings/EditorBuildSettings.asset`: `MainMenu` открывается первой, `Gameplay` — второй.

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
      Localization/
        LocalizationData.cs
        LocalizationTable.cs
        LocalizationService.cs
    Gameplay/
      Bootstrap/GameplayBootstrap.cs
      Bootstrap/DebugStartWaveArgument.cs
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
      Menu/HuntSceneFlow.cs
      Menu/MainMenuController.cs
      Menu/GameSettings.cs
      Menu/GameSettingsData.cs
      Menu/SettingsPanelController.cs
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

Пакет сохранения `com.zeph1rr.zeph1rrgamebase` подключён в `Packages/manifest.json` по SSH с пином на коммит и живёт в `Library/PackageCache`; его сборка `Zeph1rrGameBase` доступна только `Hunter.Presentation`.

Подробности по ECS — [[ECS]], по визуализации — [[Presentation]].
