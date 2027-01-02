# ECS-реализация

Версия: v0.11
Обновлено: 02.01.2027

---

## 1. Компоненты

### 1.1 Мир, игрок и представление

| Компонент | Поля | Файл | Назначение |
|---|---|---|---|
| `ArenaBounds` | `float2 Extents` | `Components/ArenaComponents.cs` | Половина размеров арены |
| `PlayerTag` | — | `Components/PlayerComponents.cs` | Маркер игрока |
| `MoveSpeed` | `float Value` | `Components/PlayerComponents.cs` | Скорость движения игрока и врагов |
| `PlayerInput` | `float2 Move`, `float2 Aim`, `bool AttackHeld`, `bool AutoAttack`, `bool AbilityPressed`, `bool ShamanAbilityPressed`, `bool PetAbilityPressed`, `bool ExitPressed` | `Components/PlayerComponents.cs` | Снимок ввода на кадр |
| `PlayerBaseStats` | `MaxHealth`, `Damage`, `AttackCooldown`, `MoveSpeed`, `AbilityCooldown`, `SplashRadius` | `Components/PlayerComponents.cs` | Базовые характеристики до улучшений; по ним рестарт сбрасывает модификаторы |
| `ViewId` | `int Value` | `Components/PlayerComponents.cs` | Индекс prefab-а в реестре |
| `ViewTint` | `float4 Value` | `Components/ViewComponents.cs` | Необязательный множитель цвета представления |
| `ViewScale` | `float Value` | `Components/ViewComponents.cs` | Необязательный масштаб представления |

`ViewTint` и `ViewScale` появились в M2: они позволяют использовать один prefab (`TrainingDummy.prefab`) для снежного зверя, северного стрелка, снаряда, ресурса и лечебного предмета. Различие задаётся данными сущности, а не отдельными ассетами. Это текущее временное визуальное решение; замена спрайтов описана в `Presentation.md`.

### 1.2 Здоровье и состояние

| Компонент | Поля | Файл | Назначение |
|---|---|---|---|
| `Health` | `float Current`, `float Max` | `Components/HealthComponents.cs` | Здоровье |
| `Armor` | `float Value` | `Components/HealthComponents.cs` | Доля изменения входящего урона |
| `CollisionRadius` | `float Value` | `Components/HealthComponents.cs` | Радиус круглого коллайдера |
| `DeadTag` | — | `Components/HealthComponents.cs` | Сущность мертва, ждёт респавна или уничтожения |
| `HitFlash` | `float Timer` | `Components/HealthComponents.cs` | Таймер подсветки попадания |
| `RespawnOnDeath` | `float2 SpawnPosition`, `float Delay`, `float Timer` | `Components/HealthComponents.cs` | Параметры возрождения |

### 1.3 Бой

| Компонент | Поля | Файл | Назначение |
|---|---|---|---|
| `AttackStats` | `Damage`, `Range`, `Cooldown`, `Remaining`, `Shape`, `Radius`, `SecondaryDamageRatio` | `Components/CombatComponents.cs` | Обычная атака игрока и врагов |
| `Ability` | `Id`, `Cooldown`, `Remaining`, `Radius`, `Damage` | `Components/CombatComponents.cs` | Кулдаун-способность игрока |
| `DamageRequests` | `Entity Target`, `float Amount` | `Components/CombatComponents.cs` | Буфер отложенного урона |
| `MeleeAttackEffects` | `float2 Position`, `float Radius`, `MeleeEffectOwner Owner` | `Components/CombatComponents.cs` | Буфер событий ближних ударов для показа коллайдера атаки |
| `EnemyTag` | — | `Components/EnemyComponents.cs` | Маркер врага |
| `EnemyAi` | `EnemyRole Role`, `EnemyState State`, `float PreferredDistance` | `Components/EnemyComponents.cs` | Поведение врага |
| `DesiredVelocity` | `float2 Value` | `Components/EnemyComponents.cs` | Направление движения от AI |
| `ProjectileSpawner` | `Speed`, `Lifetime`, `Radius`, `float4 Tint`, `Scale` | `Components/EnemyComponents.cs` | Параметры снаряда стрелка и босса |
| `DropOnDeath` | `int Count`, `float4 Tint`, `Scale`, `float4 HealTint`, `HealScale` | `Components/EnemyComponents.cs` | Награда за убийство: ресурсы и редкий лечебный предмет |
| `ChargeAttack` | `MinRange`, `MaxRange`, `TelegraphTime`, `DashSpeed`, `DashDuration`, `Damage`, `RecoverTime`, `Cooldown`, `ContactPadding`, `Timer`, `CooldownRemaining`, `bool HitRegistered` | `Components/EnemyComponents.cs` | Этапы рывка спринтера |
| `BossTag` | — | `Components/EnemyComponents.cs` | Маркер босса |
| `BossState` | `int Phase`, `float ProjectileTimer`, `bool SummonDone` | `Components/EnemyComponents.cs` | Фаза босса, таймер снаряда и флаг призыва |

`DamageRequests` и `MeleeAttackEffects` — `IBufferElementData`. В мире существует ровно по одной сущности с каждым буфером (синглтоны), создаются в `GameplayBootstrap`.

`MeleeAttackEffects` наполняют Burst-системы боя (`PlayerAttackSystem`, `EnemyAiSystem`, `BossAiSystem`) через `MeleeEffectBuffer.TryAdd` (`Scripts/Gameplay/Effects/MeleeEffectBuffer.cs`), а забирает presentation-система `MeleeAttackVisualSystem`. Событие описывает **фактический** коллайдер удара, по которому система решила, кто попал:

- игрок — круг радиуса `AttackStats.Radius` (Splash-урон) вокруг основной цели;
- враг ближнего боя и босс — круг радиуса `AttackStats.Range + CollisionRadius врага + CollisionRadius игрока` вокруг атакующего;
- спринтер событий не пишет: у него телеграф рывка и контактный урон.

Буфер необязателен: если его нет, системы боя работают без показа. `MeleeEffectBuffer` отбрасывает события с радиусом меньше `MeleeEffectDefaults.MinRadius` и не даёт буферу превысить `MeleeEffectDefaults.MaxQueued` (64), поэтому при выключенном presentation-слое буфер не растёт бесконечно.

### 1.4 Снаряды и ресурсы

| Компонент | Поля | Файл | Назначение |
|---|---|---|---|
| `ProjectileTag` | — | `Components/ProjectileComponents.cs` | Маркер снаряда |
| `Projectile` | `Damage`, `Speed`, `Lifetime`, `Remaining`, `HitRadius`, `float2 Direction`, `Entity Owner` | `Components/ProjectileComponents.cs` | Полёт и урон снаряда |
| `PickupTag` | — | `Components/PickupComponents.cs` | Маркер выпавшего предмета |
| `ResourceDrop` | `int Value` | `Components/PickupComponents.cs` | Сколько ресурсов даёт предмет |
| `HealDrop` | `float Amount` | `Components/PickupComponents.cs` | Сколько здоровья восстанавливает предмет |
| `ResourceWallet` | `int Value`, `int RelicValue` | `Components/PickupComponents.cs` | Собранные Припасы и Реликвии, синглтон |

### 1.5 Enum-ы и определения

| Тип | Значения | Файл |
|---|---|---|
| `AttackShape` | `Splash`, `Line`, `Projectile` | `Core/CombatEnums.cs` |
| `AbilityId` | `Spin` | `Core/CombatEnums.cs` |
| `EnemyId` | `SnowBeast`, `NorthernShooter`, `Sprinter`, `Boss` | `Core/CombatEnums.cs` |
| `EnemyRole` | `Melee`, `Ranged`, `Sprinter`, `Boss` | `Core/CombatEnums.cs` |
| `EnemyState` | `Idle`, `Chase`, `Attack`, `Reposition`, `Telegraph`, `Dash`, `Recover` | `Core/CombatEnums.cs` |
| `MeleeEffectOwner` | `Player`, `Enemy` | `Core/CombatEnums.cs` |
| `UpgradeId` | `Damage`, `AttackSpeed`, `MoveSpeed`, `MaxHealth`, `AbilityCooldown`, `SplashRadius` | `Core/UpgradeEnums.cs` |

`UpgradeDefinition` (`Core/UpgradeDefinition.cs`) — текстовая карточка улучшения: `UpgradeId`, название и описание. `UpgradeCatalog` (`Core/UpgradeCatalog.cs`) — встроенный каталог всех шести улучшений MVP с русскими текстами.

`UpgradeEffects` (`Core/UpgradeEffects.cs`) — чистые формулы применения улучшений к `PlayerStats` (структура тех же шести характеристик). Вынесены из ECS, чтобы их можно было проверить без мира.

`EnemyDefinition` (`Core/EnemyDefinition.cs`) — `[Serializable]`-описание типа врага: роль, `DangerValue`, `ViewId`, здоровье, броня, скорость, радиус, параметры атаки, снаряда, дропа, цвет и масштаб представления.

`EnemyCatalog` (`Core/EnemyCatalog.cs`) — `ScriptableObject` с массивом `EnemyDefinition`. Если в `GameplayBootstrap` ассет не назначен, вызывается `EnemyCatalog.CreateDefault()` со встроенными определениями MVP: снежный зверь, северный стрелок, спринтер и босс.

### 1.6 Состояние охоты

| Компонент | Поля | Файл | Назначение |
|---|---|---|---|
| `HuntState` | `HuntPhase Phase`, `int WaveNumber`, `int TotalWaves`, `float PhaseTimer`, `uint RandomSeed`, `int BossWaveInterval`, `bool WaveGenerationPending`, `uint UpgradeSeed`, `int PendingWaveNumber`, `int UpgradeScreenWave`, `int UpgradeScreensLeft`, `bool UpgradeGenerationPending`, `int SelectedUpgradeIndex`, `bool UpgradeChoiceRequested`, `bool StartRequested`, `bool RestartRequested`, `bool ExitRequested`, `bool ContinueRequested`, `bool FledDuringWave`, `bool ShameApplied`, `bool TribeRequested`, `bool MenuRequested` | `Components/HuntComponents.cs` | Синглтон состояния охоты и request-флаги UI |
| `HuntWaveState` | `int AliveEnemies`, `int QueuedEnemies`, `int TotalEnemies`, `float SpawnTimer` | `Components/HuntComponents.cs` | Счётчики текущей волны |
| `SpawnQueue` | `EnemyId Id` | `Components/HuntComponents.cs` | Буфер-очередь состава волны |
| `UpgradeChoices` | `UpgradeId Id` | `Components/HuntComponents.cs` | Буфер из трёх вариантов улучшения для текущего экрана выбора |
| `WaveEnemyTag` | — | `Components/HuntComponents.cs` | Враг создан волной и входит в её подсчёт |
| `HuntCombatTag` | — | `Components/HuntComponents.cs` | Разрешение боя: есть только в фазе `WaveActive` |
| `DebugStartWave` | `int Wave` | `Components/DebugComponents.cs` | Отладочный старт с выбранной волны; добавляется только в редакторе и development-сборке |

`HuntState`, `HuntWaveState`, буферы `SpawnQueue` и `UpgradeChoices` живут на одной синглтон-сущности, созданной `GameplayBootstrap`. `HuntPhase` (`Core/HuntEnums.cs`) содержит `Preparing`, `UpgradeSelection`, `WaveActive`, `WaveCleared`, `Victory`, `Defeat`, `Exited`, `BetweenWaves`, `EscapeConfirm` и `Expelled`.

Seed-ы и поля выбора улучшения:

- `RandomSeed` — seed состава волн; перевыбирается при подтверждении старта новой охоты и сохраняется на всех её волнах;
- `UpgradeSeed` — отдельный seed выбора карточек; перевыбирается при старте и рестарте охоты;
- `PendingWaveNumber` — волна, которая начнётся после выбора улучшения или после решения «остаться»;
- `UpgradeScreenWave` — волна, по которой сгенерированы карточки текущего экрана; совпадает с `PendingWaveNumber`, кроме цепочки отладочного старта;
- `UpgradeScreensLeft` — сколько экранов выбора осталось, включая текущий; больше нуля только при отладочном старте;
- `UpgradeGenerationPending` — буфер `UpgradeChoices` нужно заполнить;
- `SelectedUpgradeIndex` — индекс выбранной карточки, `-1` — выбор не сделан;
- `UpgradeChoiceRequested` — UI просит применить выбранное улучшение;
- `ContinueRequested` — UI экрана решения просит продолжить охоту (в том числе «Остаться» на подтверждении побега);
- `ExitRequested` — выход из охоты (кнопка экрана решения, подтверждение побега или Esc);
- `FledDuringWave` — игрок покинул бой во время волны: итог накладывает «Позор племени»;
- `ShameApplied` — добыча текущей охоты уже урезана дебаффом «Позор племени»; флаг нужен только итоговому экрану;
- `TribeRequested` — вернуться в Племя с итогового экрана; флаг читает `HuntSceneFlow` и загружает сцену `Tribe`;
- `MenuRequested` — вернуться в главное меню после изгнания; флаг читает `HuntSceneFlow` и загружает `MainMenu`.

### 1.7 Прогресс забега

| Компонент | Поля | Файл | Назначение |
|---|---|---|---|
| `RunStateTag` | — | `Components/RunComponents.cs` | Маркер единственной сущности прогресса забега |
| `RunProgress` | `FixedString32Bytes CharacterName`, `int SlotIndex`, `int HuntNumber`, `int Supplies`, `int Relics`, `int LastBuildHuntNumber`, `bool ShameActive`, `bool ExpulsionRequested`, `bool SaveRequested` | `Components/RunComponents.cs` | Постоянный прогресс между охотами и флаг записи сейва; `LastBuildHuntNumber` — номер охоты последней постройки, ограничивает один проект за охоту; `ShameActive` — действует «Позор племени»; `ExpulsionRequested` — забег завершён изгнанием, `RunSaveSystem` удаляет файл слота |
| `RunStatistics` | `int CompletedHunts`, `Victories`, `Defeats`, `BossesKilled`, `EnemiesKilled`, `RelicsCollected` | `Components/RunComponents.cs` | Счётчики и трофеи для Шатра охотника: охоты, победы, поражения, убитые враги (включая боссов) и собранные Реликвии |
| `RunQuest` | `int ActiveQuestIndex`, `int Progress`, `int VictoryTarget` | `Components/RunComponents.cs` | Номер текущего задания вождя, засчитанные победы и цель по победам (`0` — задание не про победы); цель передаётся числом, чтобы `HuntStateSystem` оставался Burst-совместимым, и заполняется в `RunStateFactory` и `TribeController` (при выдаче награды) из каталога |
| `RunCampfire` | `int EventIndex`, `CampfireBuffId BuffId`, `int BuffHuntsLeft` | `Components/RunComponents.cs` | Событие Большого костра, ожидающее ответа (−1 — события нет), и временный бафф с остатком охот |
| `RunBuilding` | `BuildingId Id` | `Components/RunComponents.cs` | Буфер построенных зданий |
| `RunUpgradeLevelElement` | `UpgradeId Id`, `int Level` | `Components/RunComponents.cs` | Буфер постоянных улучшений Шатра жрицы |

Сущность прогресса создаёт и заменяет только `RunStateFactory` (`Bootstrap/RunStateFactory.cs`) по снимку `RunSnapshot`: меню при новой игре и загрузке слота. Имя хранится в `FixedString32Bytes`, потому что система охоты Burst-совместима и не может читать managed-строки. Сущность переживает смену сцен: `HuntWorldCleaner` удаляет только сущности охоты и намеренно не трогает `RunStateTag`.

---

## 2. Системы

Все системы находятся в `Assets/Hunter/Scripts/Gameplay/Systems`. Порядок задаётся атрибутами `UpdateAfter`, а не порядком создания.

| № | Система | Тип | Порядок | Ответственность |
|---|---|---|---|---|
| 1 | `HuntStateSystem` | Burst | перед `WaveSpawnSystem` | Фазы охоты, старт (включая отладочный с выбранной волны), решение между волнами, применение улучшения, поражение, победа, рестарт, выдача `HuntCombatTag`, перенос добычи в прогресс забега при завершении |
| 2 | `UpgradeGenerationSystem` | Burst | после `HuntStateSystem`, перед `WaveSpawnSystem` | Заполнение `UpgradeChoices` тремя вариантами для будущей волны |
| 3 | `WaveSpawnSystem` | Burst | после `HuntStateSystem` | Генерация состава волны в `SpawnQueue` |
| 4 | `EnemySpawnSystem` | managed | после `WaveSpawnSystem` | Создание врагов группами с интервалом |
| 5 | `PlayerMovementSystem` | Burst | — | Движение игрока по вводу, ограничение ареной |
| 6 | `PlayerAttackSystem` | Burst | после Movement | Кулдауны, Splash-атака, «раскрутка» |
| 7 | `EnemyAiSystem` | Burst | после Movement | Ближний и дальний бой врагов без рывка и боссовой логики |
| 8 | `SprinterAiSystem` | Burst | после `EnemyAiSystem` | Телеграф, рывок, восстановление спринтера |
| 9 | `BossAiSystem` | Burst | после `SprinterAiSystem` | Сближение, удар и снаряд/веер босса |
| 10 | `EnemyMovementSystem` | Burst | после `BossAiSystem` | Движение врагов по `DesiredVelocity`, границы арены |
| 11 | `EnemySeparationSystem` | Burst | после Movement | Расталкивание пересекающихся врагов |
| 12 | `ProjectileSystem` | Burst | после AI | Полёт снарядов, попадание в игрока, время жизни |
| 13 | `DamageSystem` | Burst | после Attack, AI, Projectile | Применение урона, броня, `DeadTag` |
| 14 | `BossPhaseSystem` | managed | после `DamageSystem`, перед `WaveClearSystem` | Переход босса во вторую фазу, усиление и призыв |
| 15 | `HitFlashSystem` | Burst | после Damage | Затухание подсветки |
| 16 | `RespawnSystem` | Burst | после Damage | Возрождение сущностей с `RespawnOnDeath` |
| 17 | `DeathSystem` | Burst | после Respawn | Уничтожение мёртвых врагов и дроп ресурсов |
| 18 | `PickupSystem` | Burst | после Death | Подбор предметов в радиусе и автосбор оставшегося дропа в конце волны |
| 19 | `WaveClearSystem` | Burst | после Pickup | Подсчёт живых врагов и завершение волны |

Восемь боевых систем (5–12) требуют `HuntCombatTag` через `RequireForUpdate`. Компонент добавляет и снимает `HuntStateSystem`, поэтому бой тикает только в `WaveActive`. `DamageSystem`, `BossPhaseSystem`, `DeathSystem`, `RespawnSystem` и `PickupSystem` работают всегда: они дожимают уже заказанный урон, переводят босса в новую фазу, убирают трупы, а `PickupSystem` собирает дроп в радиусе и забирает остаток, когда волна закончилась (даже если игрок уже выбирает улучшение).

Presentation-системы `ViewSyncSystem` и `MeleeAttackVisualSystem` работают в `PresentationSystemGroup` и описаны в [[Presentation]].

Игрок и мёртвые сущности исключены из движения и атаки через `.WithNone<DeadTag>()`.

### 2.1 Фазы охоты

```
Preparing --StartRequested--> UpgradeSelection (волна 1)
UpgradeSelection --UpgradeChoiceRequested--> WaveActive
UpgradeSelection --Esc--> Exited
WaveActive --игрок мёртв--> Defeat
WaveActive --ExitRequested (Esc)--> EscapeConfirm
EscapeConfirm --ContinueRequested--> WaveActive
EscapeConfirm --ExitRequested, «Позора» нет--> Exited («Позор племени»)
EscapeConfirm --ExitRequested, «Позор» уже действует--> Expelled (изгнание)
WaveActive --очередь и арена пусты--> WaveCleared
WaveCleared --PhaseTimer истёк, волна не последняя и номер следующей < DecisionMinWave--> UpgradeSelection (следующая волна)
WaveCleared --PhaseTimer истёк, номер следующей >= DecisionMinWave--> BetweenWaves
BetweenWaves --ContinueRequested--> UpgradeSelection (следующая волна)
BetweenWaves --ExitRequested--> Exited
WaveCleared --PhaseTimer истёк, последняя волна--> Victory
WaveCleared --Esc--> Exited
Victory / Defeat / Exited --RestartRequested--> UpgradeSelection (волна 1)
Victory / Defeat / Exited --TribeRequested (HuntSceneFlow)--> сцена Tribe
Expelled --MenuRequested (HuntSceneFlow)--> сцена MainMenu
```

- Перед итоговым экраном охота рассчитывается один раз: `SettleHunt` переносит `ResourceWallet` в `RunProgress` (при `Defeat` остаётся `RunRules.DefeatResourcePercent` = 75%), увеличивает `HuntNumber`, обновляет `RunStatistics` (охоты, победы, поражения, боссы, собранные Реликвии) и засчитывает победу текущему заданию `RunQuest` по числовой цели `VictoryTarget`, после чего ставит `RunProgress.SaveRequested`. Действующий «Позор племени» умножает добычу на `RunRules.ShameResourcePercent` = 50%, после расчёта снимается, а итог помечается `HuntState.ShameApplied`. Побег из боя оставляет полную добычу, но ставит `RunProgress.ShameActive`. Изгнание ничего не переносит: `SettleHunt` ставит только `RunProgress.ExpulsionRequested`, а `RunSaveSystem` удаляет файл слота через `RunSaveStorage.DeleteSlot`. Там же `SettleCampfire` уменьшает остаток баффа и разыгрывает новое событие `RunCampfire` броском из seed улучшений и номера завершённой охоты; после первой охоты событие не выпадает, а пока предыдущее ждёт ответа, новое не появляется. Записывает файл `RunSaveSystem` в `PresentationSystemGroup`. `DeathSystem` увеличивает `RunStatistics.EnemiesKilled` при уничтожении каждого врага, включая босса.

- Выбор улучшения показывается перед каждой волной, включая первую. Пока идёт выбор, `HuntCombatTag` снят, поэтому движение, атака, AI и снаряды не тикают — это и есть пауза симуляции.
- Начиная со второй волны перед выбором улучшения открывается `BetweenWaves`: игрок решает, остаться в охоте (кнопка «Остаться», Space или Enter) или выйти (кнопка «Выйти из охоты» или Esc). Улучшения в этой фазе ещё не генерируются — буфер `UpgradeChoices` заполняется только после `ContinueRequested`. Порог задаёт `HuntDefaults.DecisionMinWave = 2`.
- Применённое улучшение сразу меняет `Health`, `AttackStats`, `MoveSpeed` и `Ability` игрока; накопленные улучшения живут до конца охоты.
- Стартовый экран показывает фазу `Preparing`, итоговый — `Victory`, `Defeat`, `Exited` и `Expelled`.
- Esc во время волны открывает `EscapeConfirm` с тем же экраном решения: бой на паузе, «Остаться» возвращает в `WaveActive`, «Выйти из охоты» завершает охоту побегом. Без действующего «Позора» охота заканчивается фазой `Exited` и накладывает дебафф, с действующим — фазой `Expelled`: забег завершён, файл сохранения удалён, охотник возвращается в главное меню.
- Рестарт удаляет волновых врагов, снаряды и дроп, сбрасывает улучшения по `PlayerBaseStats`, лечит игрока, переносит его в центр, обнуляет кошелёк и открывает выбор улучшения для первой волны.
- Возврат в Племя не меняет фазу: `HuntScreenSystem` ставит `TribeRequested`, `HuntSceneFlow` загружает `Tribe`, а `GameplayBootstrap` перед следующей охотой удаляет все сущности охоты через `HuntWorldCleaner` и создаёт мир заново. Сущность прогресса забега остаётся.

### 2.1.1 Отладочный старт

**Только редактор и development-сборки.**
- `DebugStartWave` добавляет `GameplayBootstrap` только при `Application.isEditor || Debug.isDebugBuild`; номер волны берёт `DebugStartWaveArgument` из аргумента `-hunter-start-wave N` (0 при отсутствии или ошибке разбора).
- На стартовом экране значение меняют кнопки `−`/`+` из `HuntScreenSystem`; они пишут компонент напрямую, симуляция его не перезаписывает.
- При `StartRequested` `HuntStateSystem` сначала вызывает `TryBeginDebugWave`: если компонент есть и `Wave > 1`, открывается цепочка экранов выбора — по одному за каждую пропущенную волну (`UpgradeScreensLeft = Wave − 1`). `PendingWaveNumber` всё это время остаётся выбранной волной, а `UpgradeScreenWave` перебирает пропущенные волны `1…Wave-1`, поэтому наборы карточек на экранах различаются. После последнего выбора вызывается `BeginWave` для выбранной волны. Если отладочный старт выключен, открывается обычный `UpgradeSelection` для первой волны.
- Выбранное на каждом экране улучшение применяется тем же `ApplyUpgrade`, что и в обычной охоте, поэтому отладочная прокачка эквивалентна обычной.
- `Restart` вызывает `TryBeginDebugWave` повторно: после рестарта с итогового экрана охота снова начинается с выбранной волны и снова показывает цепочку экранов.

### 2.2 Генерация волны

`WaveGenerator` (`Core/WaveGenerator.cs`) — чистая функция без ECS:

- `WaveDanger = HuntDefaults.WaveDangerCoefficient × WaveNumber` (5 × номер волны);
- состав набирается жадно, пока сумма `DangerValue` не совпадёт с `WaveDanger`;
- пул расширяется: снежный зверь доступен всегда, северный стрелок — со второй волны, спринтер — с третьей;
- шанс выбрать стрелка — `WaveRuleDefaults.ShooterChancePercent` (35), спринтера — `SprinterChancePercent` (25), но только если `DangerValue` помещается в остаток;
- каждая волна, кратная `HuntDefaults.BossWaveInterval` (5), — боссовая: `IsBossWave` возвращает `true`, босс ставится первым в очередь (`DangerValue` 20), остаток опасности добирается обычными врагами;
- выбор идёт через `WaveRandom` (xorshift32) по seed и номеру волны, поэтому состав предсказуем и пригоден для EditMode-тестов.

`WaveSpawnSystem` вызывает генератор один раз на волну, когда `HuntState.WaveGenerationPending = true`, и перекладывает результат в `SpawnQueue`.

### 2.3 Спавн и зачистка

- `EnemySpawnSystem` — managed-система: уменьшает `HuntWaveState.SpawnTimer`, раз в `SpawnGroupInterval` забирает до `SpawnGroupSize` врагов из начала очереди и создаёт их через `EnemyFactory`.
- Точка спавна выбирается на случайной стороне арены с отступом `SpawnEdgeMargin` от края.
- Очередь читается до создания сущностей: структурные изменения инвалидируют `DynamicBuffer`.
- `WaveClearSystem` каждый кадр обновляет `AliveEnemies` по `WaveEnemyTag` без `DeadTag`. Волна считается зачищенной, когда `TotalEnemies > 0`, `AliveEnemies == 0` и `QueuedEnemies == 0`; тогда ставится `WaveCleared`, таймер `WaveClearDelay` и снимается `HuntCombatTag`.
- `EnemyFactory` (`Scripts/Gameplay/Spawning/EnemyFactory.cs`) — общий код создания врага для bootstrap-а, системы спавна и призыва босса. По `EnemyRole` он выдаёт `ChargeAttack` спринтеру, `BossTag` и `BossState` боссу, `ProjectileSpawner` стрелку и боссу.
- Призванные боссом звери создаются с `waveEnemy = true`, получают `WaveEnemyTag` и учитываются в `HuntWaveState.TotalEnemies`.

### 2.4 Выбор улучшения

`UpgradeGenerator` (`Core/UpgradeGenerator.cs`) — чистая функция без ECS:

- пул MVP — все значения `UpgradeId` (6 штук, перечисление непрерывно с нуля);
- генератор выбирает 3 уникальных улучшения без повторов;
- seed выбора хранится отдельно в `HuntState.UpgradeSeed`; при старте и рестарте охоты `HuntStateSystem` перемешивает его со временем запуска, поэтому каждый забег предлагает другой набор;
- внутри одной охоты выбор детерминирован: `WaveRandom` получает `UpgradeSeed`, номер будущей волны и `UpgradeRuleDefaults.SeedOffset`, чтобы порядок не совпадал с составом волны;
- одинаковые `UpgradeSeed` и номер волны всегда дают одинаковый набор — это используется в автоматических проверках.

Порядок работы:

1. `HuntStateSystem` переводит охоту в `UpgradeSelection`, записывает `PendingWaveNumber` и ставит `UpgradeGenerationPending`.
2. `UpgradeGenerationSystem` вызывает генератор, заполняет буфер `UpgradeChoices` и сбрасывает `SelectedUpgradeIndex` в `-1`.
3. UI показывает три карточки из `UpgradeCatalog`. Выбор ставит `SelectedUpgradeIndex` и `UpgradeChoiceRequested`.
4. `HuntStateSystem` собирает текущие характеристики игрока в `PlayerStats`, применяет `UpgradeEffects.Apply`, записывает результат обратно в компоненты и вызывает `BeginWave`.

Формулы `UpgradeEffects`:

| Улучшение | Эффект |
|---|---|
| `Damage` | урон × 1.15 |
| `AttackSpeed` | кулдаун атаки ÷ 1.15, не ниже `MinAttackCooldown` |
| `MoveSpeed` | скорость × 1.10 |
| `MaxHealth` | максимум здоровья +20 и лечение на 20 (не выше нового максимума) |
| `AbilityCooldown` | кулдаун способности × 0.90, не ниже `MinAbilityCooldown` |
| `SplashRadius` | радиус Splash × 1.15 |

---

## 3. Конвейер атаки

### 3.1 Обычная атака игрока

`PlayerAttackSystem` каждый кадр:

1. Уменьшает `AttackStats.Remaining` и `Ability.Remaining` до нуля.
2. Считает множители пассивки Берсерка по текущему здоровью: отдельно для урона и для скорости обычной атаки.
3. Если `AbilityPressed` (клавиша 1) и способность готова — применяет «раскрутку».
4. Если `AttackHeld` или `AutoAttack` и атака готова — ищет основную цель.

Выбор основной цели:

- враг должен иметь `EnemyTag`, `Health`, `CollisionRadius`, `LocalTransform` и не иметь `DeadTag`;
- дистанция сравнивается с `AttackStats.Range + CollisionRadius` цели;
- при обычной атаке направление на цель должно давать скалярное произведение с прицелом не меньше `AttackAimMinDot`;
- при включённой автоатаке (`AutoAttack`) прицел игнорируется: подходит любой враг в радиусе;
- среди подходящих выбирается ближайший.

Урон:

- основная цель получает `Damage × множитель пассивки`;
- все остальные враги в радиусе `AttackStats.Radius` от основной цели получают `Damage × множитель пассивки × SecondaryDamageRatio`;
- готовность атаки сбрасывается только при найденной цели: `Cooldown / множитель скорости пассивки`, но не меньше `UpgradeRuleDefaults.MinAttackCooldown`, чтобы пассивка не пробивала общий предел скорости.

### 3.2 Способность «раскрутка»

- Активируется по `AbilityPressed` (клавиша 1), если `Ability.Remaining <= 0`.
- Наносит `Ability.Damage × множитель урона пассивки` всем врагам в радиусе `Ability.Radius` вокруг игрока; ускорение атаки на «раскрутку» не влияет.
- Кулдаун сбрасывается независимо от того, были ли враги в радиусе.
- `ShamanAbilityPressed` (клавиша 2) и `PetAbilityPressed` (клавиша 3) пока не используются: это зарезервированные слоты для заклинания Шатра шамана и способности питомца.

### 3.3 Применение урона

`DamageSystem`:

1. Складывает все запросы по каждой цели в `NativeHashMap<Entity, float>`.
2. Очищает буфер запросов.
3. Для каждой цели читает `Armor` и считает урон через `CombatMath.ComputeDamage`.
4. Вычитает урон из `Health.Current`, ограничивая снизу нулём.
5. Ставит `HitFlash.Timer = CombatConstants.HitFlashDuration`.
6. При достижении нуля добавляет `DeadTag` и, если есть `RespawnOnDeath`, запускает его таймер.
7. Проигрывает `EntityCommandBuffer`.

Формула урона и правило брони описаны в `docs/Ru/Design/Combat.md`.

### 3.4 Показ коллайдера ближнего удара

Боевые системы не рисуют эффекты сами: они складывают факт удара в буфер `MeleeAttackEffects`:

| Источник | Позиция | Радиус |
|---|---|---|
| `PlayerAttackSystem` (Splash-атака) | основная цель | `AttackStats.Radius` |
| `EnemyAiSystem` (ближний бой) | враг | `AttackStats.Range + радиус врага + радиус игрока` |
| `BossAiSystem` (ближний удар) | босс | `AttackStats.Range + радиус босса + радиус игрока` |

Запись идёт через `MeleeEffectBuffer.TryAdd` только если синглтон-буфер существует: без него бой работает как раньше. Событие живёт до конца кадра, presentation-система `MeleeAttackVisualSystem` забирает его и рисует круг ровно того же радиуса — по нему видно, кто попал под удар. Способность «раскрутка» и снаряды событий не пишут: у первого урона нет отдельного коллайдера-цели, у второго есть собственное представление снаряда.

---

## 4. AI врагов

`EnemyAiSystem` каждый кадр уменьшает `AttackStats.Remaining`, обнуляет `DesiredVelocity` и выбирает поведение. Цель — единственная сущность с `PlayerTag`, `LocalTransform`, `CollisionRadius` без `DeadTag`. Если игрока нет (мёртв), враги переходят в `EnemyState.Idle`.

`EnemyAiSystem` обрабатывает только обычных врагов: запрос исключает сущности с `BossTag` и `ChargeAttack`. Спринтером управляет `SprinterAiSystem`, боссом — `BossAiSystem`.

### 4.1 Ближний бой

- `stopDistance = AttackStats.Range + CollisionRadius врага + CollisionRadius игрока`.
- Если дистанция больше `stopDistance` — `Chase`, `DesiredVelocity` направлен к игроку.
- Иначе — `Attack`: при готовой атаке в буфер `DamageRequests` добавляется урон по игроку.

### 4.2 Дальний бой

- Если дистанция больше `AttackStats.Range` — `Chase`.
- Если дистанция меньше `EnemyAi.PreferredDistance` — `Reposition`, враг отступает.
- Иначе — `Attack`: при готовой атаке создаётся снаряд через `EntityCommandBuffer`.

### 4.3 Снаряд

Снаряд создаётся в точке `позиция стрелка + направление × (радиус стрелка + радиус снаряда + ProjectileDefaults.SpawnOffset)` и получает:

- `ProjectileTag`, `Projectile` (урон, скорость, время жизни, направление, владелец);
- `CollisionRadius`, `LocalTransform`, `ViewId = ViewIds.Projectile`;
- `ViewTint` и `ViewScale` из `ProjectileSpawner`.

`ProjectileSystem` двигает снаряды, уменьшает `Remaining` и уничтожает их при попадании в живого игрока, истечении времени жизни или выходе за границу арены с запасом `ProjectileDefaults.OutsideMargin`. Урон попадания отправляется в `DamageRequests`.

### 4.4 Движение и расталкивание

- `EnemyMovementSystem` умножает `DesiredVelocity` на `MoveSpeed` и прижимает позицию к арене с учётом `CollisionRadius`.
- `EnemySeparationSystem` попарно проверяет круги врагов (O(n²)) и раздвигает пересекающиеся пары на половину перекрытия каждую, после чего снова прижимает позиции к арене.

### 4.5 Спринтер

`SprinterAiSystem` работает с сущностями, у которых есть `ChargeAttack`. Этапы хранятся в `EnemyAi.State`:

```
Idle/Chase/Reposition --дистанция 3…7.5 и кулдаун готов--> Telegraph (0.6 с)
Telegraph --таймер истёк--> Dash (0.35 с, скорость 12)
Dash --столкновение с игроком--> Recover (1.1 с) + урон 16 один раз
Dash --таймер истёк без попадания--> Recover
Recover --таймер истёк--> Idle, кулдаун 3.2 с
```

- Вне рывка спринтер сближается, если дистанция больше `MaxRange`, и отходит, если ближе `MinRange`.
- Урон наносится только в `Dash`: при дистанции не больше `радиус спринтера + радиус игрока + ContactPadding` в `DamageRequests` добавляется `ChargeAttack.Damage`, флаг `HitRegistered` защищает от повторного урона за рывок.
- Скорость рывка задаётся множителем `DashSpeed / MoveSpeed` к `DesiredVelocity`, поэтому `EnemyMovementSystem` остаётся единственным местом перемещения.
- После рывка спринтер уязвим: не атакует и не двигается, пока идёт `Recover`.

### 4.6 Босс

`BossAiSystem` обрабатывает сущности с `BossTag`, `BossState` и `ProjectileSpawner`:

- босс сближается, пока дистанция больше `AttackRange + радиусы`, иначе переходит в `Attack`;
- ближний удар наносит `AttackStats.Damage` по кулдауну `AttackCooldown`;
- снаряд летит по таймеру `BossState.ProjectileTimer` (`BossDefaults.ProjectileCooldown`), в первой фазе — одиночный;
- во второй фазе вместо одного снаряда вылетает веер из `Phase2FanCount` (3) штук с полным разбросом `Phase2FanSpreadDegrees` (36°);
- снаряды создаются через общий `ProjectileFactory` — тот же Burst-совместимый код, что и у стрелка.

### 4.7 Вторая фаза босса

`BossPhaseSystem` — managed-система после `DamageSystem`. Она ищет живого босса с `BossState.Phase = 1`, у которого `Health.Current <= Health.Max × BossDefaults.PhaseThreshold` (50%), и выполняет переход один раз:

- `Phase = 2`;
- `MoveSpeed × 1.35`, `AttackStats.Damage × 1.3`, `AttackStats.Cooldown × 0.75`;
- `ViewTint` меняется на багровый, чтобы фаза читалась визуально;
- `SummonMinions` создаёт `BossDefaults.SummonCount` (2) снежных зверей вокруг босса через `EnemyFactory` с `waveEnemy = true`;
- `HuntWaveState.TotalEnemies` увеличивается на число призванных, поэтому `WaveClearSystem` ждёт их смерти.

Каталог врагов в систему передаёт `GameplayBootstrap` вместе с `EnemySpawnSystem`; если каталог не назначен, используется `EnemyCatalog.CreateDefault()` с предупреждением в консоль.

---

## 5. Смерть, дроп и ресурсы

- Смерть фиксируется компонентом `DeadTag`.
- `RespawnSystem` уменьшает `RespawnOnDeath.Timer`; по истечении:
  - восстанавливает `Health.Current = Health.Max`;
  - возвращает сущность в `SpawnPosition`;
  - сбрасывает подсветку;
  - удаляет `DeadTag`.
- `DeathSystem` уничтожает врагов с `DeadTag` без `RespawnOnDeath`. Если у врага есть `DropOnDeath`, рядом с местом смерти создаётся `DropOnDeath.Count` предметов с `PickupTag`, `ResourceDrop`, `ViewId = ViewIds.Resource`, случайным разлётом `0.15…0.45` и общим цветом `PickupDefaults.Tint`. Босс дополнительно роняет `RunRules.BossSupplyDrop` Припасов и `RunRules.BossRelicDrop` Реликвий отдельными предметами с цветом `PickupDefaults.RelicTint`. Дополнительно система бросает `PickupDefaults.HealChance` (5%) и при удаче добавляет ещё один предмет с `HealDrop`, `ViewId = ViewIds.Heal`, цветом `DropOnDeath.HealTint` и масштабом `DropOnDeath.HealScale`.
- `PickupSystem` уничтожает предметы в радиусе `CollisionRadius игрока + PickupDefaults.CollectRadius`: Припасы прибавляют `ResourceDrop.Value × PickupDefaults.Value` в `ResourceWallet.Value`, Реликвии — `ResourceDrop.RelicValue` в `ResourceWallet.RelicValue`, лечебные предметы увеличивают `Health.Current` на `HealDrop.Amount` с ограничением по `Health.Max`. Когда волна закончилась (состав сгенерирован, живых врагов и очереди спавна нет), система собирает весь оставшийся дроп без проверки расстояния: игрок не обязан обходить арену. Уход из охоты посреди волны дроп не собирает.
- Смерть игрока не завершает охоту мгновенно: `HuntStateSystem` видит, что нет живой сущности с `PlayerTag`, и переводит фазу в `Defeat`. Отдельного респавна игрока нет.

---

## 6. Где хранятся числа

| Что | Где |
|---|---|
| Размер арены, скорость игрока | `Core/GameplayConstants.cs` |
| Множители брони, конус прицела, пассивка, подсветка | `Core/CombatConstants.cs` |
| Волны: число волн, коэффициент опасности, интервалы спавна, seed | `Core/HuntConstants.cs`, класс `HuntDefaults` |
| Решение между волнами: минимальный номер волны | `Core/HuntConstants.cs`, класс `HuntDefaults` (`DecisionMinWave`) |
| Пул волн: волны появления стрелка и спринтера, шансы выбора | `Core/HuntConstants.cs`, класс `WaveRuleDefaults` |
| Боссовая волна: интервал и общее число волн | `Core/HuntConstants.cs`, класс `HuntDefaults` |
| Улучшения: число карточек, величины бонусов, нижние пределы кулдаунов, `SeedOffset` | `Core/UpgradeRules.cs`, класс `UpgradeRuleDefaults` |
| Характеристики Берсерка | `Core/CombatConstants.cs`, класс `BerserkDefaults` |
| Снежный зверь | `Core/CombatConstants.cs`, класс `SnowBeastDefaults` |
| Северный стрелок | `Core/CombatConstants.cs`, класс `NorthernShooterDefaults` |
| Спринтер | `Core/CombatConstants.cs`, класс `SprinterDefaults` |
| Босс и его вторая фаза | `Core/CombatConstants.cs`, класс `BossDefaults` |
| Снаряды и ресурсы | `Core/CombatConstants.cs`, классы `ProjectileDefaults`, `PickupDefaults` |
| Время и лимит событий показа коллайдеров удара | `Core/CombatConstants.cs`, класс `MeleeEffectDefaults` |
| Дроп босса и правила прогресса забега | `Core/Progress/RunRules.cs`, класс `RunRules` |
| Настройка в инспекторе | `[SerializeField]` в `GameplayBootstrap` |

Игровые значения и их обоснование — в `docs/Ru/Design/Character.md`, `docs/Ru/Design/Combat.md` и `docs/Ru/Design/Enemy.md`.

---

## 7. Аллокации и производительность

- Запросы врагов и снарядов преобразуются в `NativeArray<Entity>` и массивы с `Allocator.Temp` и освобождаются в том же кадре.
- Агрегация урона использует `NativeHashMap` с `Allocator.Temp`.
- Структурные изменения выполняются одним `EntityCommandBuffer` на систему.
- Managed-аллокаций в системах нет, кроме отладочных сообщений.
- `EnemySpawnSystem` — единственная managed-система геймплея: она не в горячем цикле, вызывается только при непустой очереди волны. Группы спавна собираются в `NativeArray` с `Allocator.Temp`.
- Перебор пар врагов O(n²) и прямые обращения `EntityManager`/`SystemAPI` к компонентам по одной сущности допустимы для MVP: на арене до 10 врагов. Оптимизация — после профилирования.
- Presentation-слой выполняет `HasComponent`/`GetComponentData` на каждую сущность с `ViewId` каждый кадр; при росте числа сущностей это первое место для перехода на `ComponentLookup`.

---

## 8. Ограничения текущей реализации

- Босс один и появляется только в боссовой волне; элитных вариантов и других боссов нет.
- Вторая фаза босса не имеет отдельных анимаций: телеграф и смена фазы читаются по цвету.
- Призыв босса всегда создаёт двух снежных зверей; других существ и повторных призывов нет.
- Спринтер не имеет элитной версии и не масштабируется отдельно от общего баланса.
- Улучшения только временные: они накапливаются до конца охоты и сбрасываются при рестарте; постоянных наград и трат ресурсов нет.
- `ResourceWallet` накапливает добычу текущей охоты и обнуляется при рестарте; при завершении охоты `HuntStateSystem` переносит её в `RunProgress` и выставляет `SaveRequested`.
- Хаб «Племя» на момент этапа 1 — заглушка: зданий, цен и постоянных улучшений в ECS ещё нет.
- Улучшения не имеют редкости, иконок и анимаций: карточки текстовые, оформление — цветные прямоугольники.
- Обычная атака игрока выбирает только одну основную цель; линия и снаряды игрока не реализованы.
- Снаряды не сталкиваются с врагами, стенами и друг другом; коллизии только «снаряд — игрок».
- Расталкивание учитывает только врагов; игрок в нём не участвует.
- Дроп не имеет анимации и задержки появления.
- Коллайдер удара показывается только у обычной Splash-атаки игрока, ближнего боя врагов и босса; у способности, снарядов и рывка спринтера своего круга нет.
- Показ коллайдеров не настраивается в инспекторе: длительность и лимит очереди заданы константами `MeleeEffectDefaults`.
- Отладочный старт существует только в редакторе и development-сборке: в релизе компонента `DebugStartWave` нет, а выданные за пропущенные волны улучшения не балансировались отдельно.

MVP (M0–M6) завершён. Дальнейшие планы — в `docs/Ru/plans/mvp.md`.
