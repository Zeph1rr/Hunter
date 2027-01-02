# Presentation-слой

Версия: v0.14
Обновлено: 02.01.2027

---

## 1. Ввод

Файл: `Assets/Hunter/Scripts/Presentation/Input/InputBridge.cs`  
Атрибут: `[DefaultExecutionOrder(100)]`

`InputBridge` — единственное место, где читается Input System. ECS-системы не обращаются к вводу напрямую.

Используется ассет `Assets/Hunter/Input/HunterInputActions.inputactions`, карта действий `Hunter`.

| Действие | Тип | Привязка | Поле `PlayerInput` |
|---|---|---|---|
| `Move` | Value (Vector2) | WASD | `Move` |
| `Aim` | PassThrough (Vector2) | позиция мыши | `Aim` (мировые координаты) |
| `Attack` | Button | ЛКМ | `AttackHeld` |
| `AbilityCharacter` | Button | 1 | `AbilityPressed` |
| `AbilityShaman` | Button | 2 | `ShamanAbilityPressed` |
| `AbilityPet` | Button | 3 | `PetAbilityPressed` |
| `Exit` | Button | Esc | `ExitPressed` |

Особенности:

- `Aim` переводится из экранных координат в мировые через камеру.
- `AttackHeld` — удержание, обычная атака повторяется по кулдауну.
- `AutoAttack` не является действием ввода: `InputBridge` каждый кадр берёт его из `GameSettings.AutoAttack`. При включённой настройке `PlayerAttackSystem` бьёт ближайшего врага в радиусе без ЛКМ и без учёта прицела.
- `AbilityPressed` — только нажатие клавиши 1 в текущем кадре; это кулдаун-способность персонажа.
- `ShamanAbilityPressed` (клавиша 2) и `PetAbilityPressed` (клавиша 3) уже читаются и лежат в `PlayerInput`, но потребителей пока нет: Шатёр шамана и питомец остаются заглушками.
- Сущность игрока ищется по `PlayerTag` и кэшируется; при уничтожении ищется заново.
- Если `InputActionAsset` не назначен, компонент пишет ошибку и отключается.

---

## 2. Синхронизация представлений

Файл: `Assets/Hunter/Scripts/Presentation/Views/ViewSyncSystem.cs`  
Группа: `PresentationSystemGroup`

Система только читает ECS.

### 2.1 Что делает

1. Запрашивает все сущности с `ViewId` и `LocalTransform`.
2. По `ViewId` берёт prefab из `ViewPrefabRegistry`.
3. Создаёт GameObject, если для сущности ещё нет представления.
4. Обновляет позицию `Transform` из `LocalTransform.Position`.
5. Подсвечивает спрайт по состоянию сущности и умножает цвет на `ViewTint`, если он есть.
6. Применяет `ViewScale` к `localScale` представления (по умолчанию 1).
7. Возвращает представления уничтоженных сущностей в пул.

### 2.2 Пул

- Пул ведётся отдельно для каждого `ViewId`.
- При уничтожении сущности GameObject не удаляется, а деактивируется и попадает в пул.
- При повторном использовании объект активируется.
- Имя объекта: `<имя prefab>_<ViewId>`.

### 2.3 Визуальные состояния

| Состояние сущности | Базовый цвет спрайта |
|---|---|
| Обычное | Белый |
| `HitFlash.Timer > 0` | Красноватый |
| Есть `DeadTag` | Белый с прозрачностью 0.35 |
| Спринтер в `Telegraph` | Пульсация белого и голубого (`TelegraphPulseSpeed = 12`) |
| Спринтер в `Dash` | Бледно-жёлтый |
| Спринтер в `Recover` | Приглушённый голубовато-серый |

Приоритет: смерть → попадание → состояние спринтера → обычное состояние. Поверх базового цвета умножается `ViewTint`, если компонент есть у сущности; альфа тоже перемножается. Так один prefab манекена отображается красным у снежного зверя, синеватым у северного стрелка, жёлтым у снаряда и зелёным у ресурса.

Цвета спринтера задаёт `ResolveSprinterColor`: `Telegraph` пульсирует через `Mathf.PingPong`, `Dash` и `Recover` имеют постоянные цвета. Это единственный телеграф рывка, отдельных эффектов и анимаций нет. Вторая фаза босса не меняет базовый цвет: её оттенок приходит через `ViewTint`, который выставляет `BossPhaseSystem`.

### 2.4 Реестр prefab-ов

Файл: `Assets/Hunter/Scripts/Presentation/Views/ViewPrefabRegistry.cs`  
Ассет: `Assets/Hunter/Config/ViewPrefabRegistry.asset`

`ViewPrefabRegistry` — `ScriptableObject` с массивом prefab-ов. Индекс массива равен `ViewId`.

| `ViewId` | Константа | Prefab | Отличие в сцене |
|---|---|---|---|
| 0 | `ViewIds.Player` | `Player_Berserker.prefab` | — |
| 1 | `ViewIds.TrainingDummy` | `TrainingDummy.prefab` | — |
| 2 | `ViewIds.SnowBeast` | `TrainingDummy.prefab` | `ViewTint` красноватый, масштаб 1 |
| 3 | `ViewIds.NorthernShooter` | `TrainingDummy.prefab` | `ViewTint` синеватый |
| 4 | `ViewIds.Projectile` | `TrainingDummy.prefab` | `ViewTint` жёлтый, `ViewScale = 0.3` |
| 5 | `ViewIds.Resource` | `TrainingDummy.prefab` | `ViewTint` зелёный, `ViewScale = 0.35` |
| 6 | `ViewIds.Sprinter` | `Enemy_Sprinter.prefab` | Собственный спрайт 16×16, цвет этапов рывка |
| 7 | `ViewIds.Boss` | `Enemy_Boss.prefab` | Собственный спрайт 32×32, `ViewTint` меняется во второй фазе |
| 8 | `ViewIds.Heal` | `TrainingDummy.prefab` | `ViewTint` красный, `ViewScale = 0.45` |

Индексы 1–5 и 8 указывают на `TrainingDummy.prefab`, различие задаётся `ViewTint` и `ViewScale`. Для спринтера и босса используются отдельные prefab-ы. Большинство игровых типов всё ещё отображается заглушками; готового набора кадров анимации и отдельных particle-спрайтов нет. Пул представлений ведётся отдельно для каждого `ViewId`.

Если prefab для `ViewId` не найден, система пишет ошибку и пропускает сущность.

### 2.5 Как добавить новый тип представления

1. Добавить константу в `Hunter.Core/ViewIds.cs`.
2. Создать prefab в `Assets/Hunter/Prefabs/Views`.
3. Увеличить массив `_prefabs` в `ViewPrefabRegistry.asset` и назначить prefab по нужному индексу.
4. Выдать создаваемой сущности `ViewId` с этой константой и `LocalTransform`.
5. Если нужен цвет или масштаб, добавить сущности `ViewTint` и/или `ViewScale`.

---

## 3. Отладочный вывод в консоль

### 3.1 Кошелёк ресурсов

Файл: `Assets/Hunter/Scripts/Presentation/Diagnostics/WalletLogSystem.cs`  
Группа: `PresentationSystemGroup`

Отладочная система только читает `ResourceWallet` и печатает каждое изменение баланса.

- Первое прочитанное значение считается стартовым балансом и не печатается.
- При изменении в консоль уходит строка вида `[Wallet] 7 -> 10 (+3)`.
- Если баланс не менялся, кадр пропускается.

Вывод сделан в managed-слое, потому что `PickupSystem` собирается Burst-компилятором, а `Debug.Log` внутри неё недоступен. Система не создаётся вручную: её создаёт ECS-мир вместе с остальными системами сборки `Hunter.Presentation`.

### 3.2 Фаза и волна охоты

Файл: `Assets/Hunter/Scripts/Presentation/Diagnostics/HuntLogSystem.cs`  
Группа: `PresentationSystemGroup`

Печатает смену фазы `HuntState` и номер волны:

- `[Hunt] старт: фаза Preparing, волн 5` — первое прочитанное состояние;
- `[Hunt] фаза Preparing -> UpgradeSelection, волна 1/5`;
- `[Hunt] фаза UpgradeSelection -> WaveActive, волна 1/5`;
- `[Hunt] фаза WaveCleared -> BetweenWaves, волна 2/5`;
- `[Hunt] волна 2/5`.

В фазе `UpgradeSelection` печатается будущая волна (`PendingWaveNumber`), поэтому строка совпадает с HUD. Журнал оставлен как диагностика, хотя номер волны уже выведен на экран.

---

## 4. HUD

Файл: `Assets/Hunter/Scripts/Presentation/UI/HudController.cs`  
Атрибут: `[DefaultExecutionOrder(200)]`

HUD — uGUI, Screen Space Overlay. Кнопок в HUD нет: `EventSystem` нужен только экранам охоты (раздел 5).

### 4.1 Структура объектов

```
HUD (Canvas, CanvasScaler, GraphicRaycaster, HudController)
  HealthBar (Image, Simple, спрайт UI_White)
    Fill (Image, Filled Horizontal, спрайт UI_White)
    HealthText (Text, создаётся в Awake)
  AbilityBar (Image, Simple, спрайт UI_White)
    Fill (Image, Filled Horizontal, спрайт UI_White)
  BossHealthBar (Image + спрайт из кода, создаётся в Awake)
    Fill (Image, Filled Horizontal, тот же спрайт)
    BossHealthText (Text, создаётся в Awake)
```

Полоса `Fill` растянута по родителю (`AnchorMin 0,0`, `AnchorMax 1,1`) с отступом 2 px: `SizeDelta = -4, -4`, `AnchoredPosition = 0, 0`. Поэтому рабочая ширина равна ширине фона минус 4 px (316 для здоровья, 236 для способности).

Полоса босса создаётся в рантайме и в сцене не хранится: ширина 760, высота 30, привязка `anchorMin/anchorMax = (0.5, 0)`, отступ снизу 56 px. Заливка вложена в фон с отступом 3 px, текст `текущее/максимум` лежит поверх заливки.

### 4.2 Требование к спрайту

`Image` типа `Filled` работает только при назначенном спрайте. Без спрайта `OnPopulateMesh` рисует обычный прямоугольник на весь `RectTransform` и **игнорирует `fillAmount`** — полоса выглядит всегда заполненной либо, при отрицательном размере, не видна вовсе.

Поэтому обе полосы и оба фона используют общий белый спрайт `Art/Placeholder/UI_White.png`, а цвет задаётся через `Image.color`. `HudController.Awake` пишет предупреждение, если у полосы нет спрайта.

Полосе босса ассет не нужен: белый спрайт 4×4 создаётся в `HudController.Awake` процедурно (как текстуры отладочных колец), чтобы полоса работала в релизной сборке без правки YAML сцены. Спрайт и его текстура уничтожаются в `OnDestroy`.

### 4.3 Что показывает

- `HealthBar/Fill.fillAmount = Health.Current / Health.Max`.
- `HealthBar/HealthText` — текст `текущее/максимум` по центру полосы (`120/120`, `74/120`). Значения округляются вверх, потому что урон и броня дают дробные числа, а игроку понятнее целые. Текст создаётся в `HudController.Awake`, использует встроенный шрифт `LegacyRuntime.ttf` и чёрную обводку `Outline` для читаемости на светлой полосе.
- `AbilityBar/Fill.fillAmount = 1 − Ability.Remaining / Ability.Cooldown`:
  - 0 сразу после применения способности;
  - 1, когда способность готова.
- `BossHealthBar` — полоса здоровья босса внизу по центру и число `текущее/максимум` поверх неё. Видна только когда `HuntState.Phase = WaveActive` и на арене есть живой босс без `DeadTag`; в остальных фазах объект выключен. Значение берётся из `Health` босса, поэтому полоса сразу отражает урон.

Заливка полосы босса создаётся в рантайме, поэтому `CreateBossBar` обязан сохранить её в поле `_bossFill` сразу после `AddComponent<Image>`: без этой ссылки `UpdateBossBar` выходит по проверке `_bossFill == null` и полоса не появляется никогда, даже при живом боссе.

Цвета: здоровье — красный `0.84, 0.22, 0.20`, способность — синий `0.36, 0.56, 0.95`. Фоны полос тёмные полупрозрачные.

Номер волны и ресурсы в HUD показывает не `HudController`, а текстовая строка `HuntStatus` на канвасе `HuntScreenSystem` (раздел 5.3): так все подписи живут на одном канвасе и не требуют ручной сборки сцены.

`HudController` ищет игрока по `PlayerTag` и босса по `BossTag + Health`, кэширует `EntityQuery` и обновляет полосы каждый кадр. При выходе из Play Mode запросы освобождаются только если ECS-мир ещё существует.

---

## 5. Экраны охоты

Файл: `Assets/Hunter/Scripts/Presentation/UI/HuntScreenSystem.cs`  
Группа: `PresentationSystemGroup`  
Реестр: `Assets/Hunter/Scripts/Presentation/UI/HuntScreenPrefabRegistry.cs`, ассет `Assets/Hunter/Config/HuntScreenPrefabRegistry.asset`  
Prefab-ы: `Assets/Hunter/Prefabs/UI/Gameplay/`

В рантайме система создаёт только канвас `HuntScreens` и `EventSystem`, а вёрстку окон берёт из префабов через `HuntScreenPrefabRegistry`. Экран можно менять в редакторе без правки кода: система показывает нужный префаб и обновляет содержимое через компоненты-представления.

### 5.1 Что создаётся

```
HuntScreens (Canvas, Screen Space Overlay, sortingOrder 10) — создаётся в рантайме
  HuntStartScreen(Clone)     — prefab HuntStartScreen
  HuntResultScreen(Clone)    — prefab HuntResultScreen
  HuntUpgradeScreen(Clone)   — prefab HuntUpgradeScreen
  HuntDecisionScreen(Clone)  — prefab HuntDecisionScreen
  HuntStatus(Clone)          — prefab HuntStatus
```

Состав префабов:

| Prefab | Компонент-представление | Содержимое |
|---|---|---|
| `HuntStartScreen` | `HuntStartScreenView` | `Title` «ОХОТА», `Subtitle` «Отбей 5 волн и выживи», `Resources`, кнопка «Начать охоту», `DebugWaveRow` с `−`, подписью и `+` |
| `HuntResultScreen` | `HuntResultScreenView` | `Title` («ПОБЕДА» / «ПОРАЖЕНИЕ» / «ОХОТА ЗАВЕРШЕНА» / «ИЗГНАНИЕ»), `Subtitle`, `Resources`, одна кнопка «В племя» (после изгнания — «В главное меню») |
| `HuntUpgradeScreen` | `HuntUpgradeScreenView` | заголовок «ВЫБЕРИТЕ УЛУЧШЕНИЕ», `UpgradeHint`, три вложенных prefab-инстанса `HuntUpgradeCard` |
| `HuntUpgradeCard` | `HuntUpgradeCardView` | `Title`, `Description`, `Hotkey`; используется всеми тремя слотами |
| `HuntDecisionScreen` | `HuntDecisionScreenView` | заголовок «ПРОДОЛЖИТЬ ОХОТУ?» или «ПОКИНУТЬ БОЙ?», `DecisionHint`, кнопки «Остаться» и «Выйти из охоты» |
| `HuntStatus` | `HuntStatusView` | текст «Волна N/M    Припасы: K  Реликвии: R» в правом верхнем углу |

- Кнопки несут компонент `HuntButtonView`: ссылка на `Button`, цвета обычного состояния и наведения, доступ к `Image` и `RectTransform`. Карточка улучшения хранит ссылки на фон и тексты, поэтому система заполняет её через `SetContent`.
- `HuntUpgradeScreen` содержит три prefab-инстанса `HuntUpgradeCard` (`UpgradeCard1..3`) шириной 420 и высотой 380 с зазором 40; вложенность видна в префабе, поэтому карточку можно править один раз для всех слотов.
- Canvas использует `CanvasScaler` с референсным разрешением 1920×1080 и `matchWidthOrHeight = 0.5`.
- Шрифт задан в префабах: встроенный `LegacyRuntime.ttf` (запасной вариант — `Arial.ttf`).
- Спрайты окон лежат в `Assets/Hunter/Images/UI/Gameplay` и назначены в префабах: фон и рамка (`game_menu_background`, `game_menu_background_hr`), кнопки (`game_menu_button_1_hr`, `game_menu_button_3_hr`). Карточка улучшения использует общий фон из этого набора.
- Если в сцене нет `EventSystem`, система создаёт его; если у существующего `EventSystem` нет модуля ввода, добавляется `InputSystemUIInputModule`. Legacy `StandaloneInputModule` не работает, потому что проект использует только новый Input System.
- UI собирается лениво и только в активной сцене `Gameplay`: ECS-мир переживает смену сцены, поэтому после возврата в меню канвас `HuntScreens` уничтожается вместе с экземплярами префабов, а при повторном входе в охоту `BuildUi` создаёт их заново и сбрасывает флаги диагностики.
- Если реестр не назначен или в нём нет префаба, система пишет ошибку с именем экрана и работает без этого окна; если на корне префаба нет компонента-представления, ошибка называет объект и тип компонента.
- Чтобы добавить или заменить окно, достаточно создать префаб в `Assets/Hunter/Prefabs/UI/Gameplay` и назначить его в `HuntScreenPrefabRegistry.asset`; сцена `Gameplay` при этом не меняется.
- Постоянные подписи префабов (заголовки, названия кнопок, подписи полей) несут компонент `LocalizedText` с ключом из `Resources/translations.json`; система по-прежнему заполняет только динамические тексты — статус, подсказки с номерами волн, итог и карточки улучшений — через `LocalizationService` (раздел 10.2).

### 5.2 Связь с ECS

- `Preparing` — виден стартовый экран.
- `UpgradeSelection` — виден экран выбора улучшения, подпись показывает будущую волну из `PendingWaveNumber`. При отладочном старте экранов несколько, и подпись показывает прогресс: `Улучшение k из N` (`UpgradeScreenWave` и `UpgradeScreensLeft`).
- `BetweenWaves` — виден экран решения «остаться или выйти»; подпись показывает, какая волна пройдена. До выбора «остаться» карточки улучшения не генерируются.
- `EscapeConfirm` — тот же экран решения с заголовком `hunt.escape.title` и подсказкой `hunt.escape.hint` о «Позоре племени» и изгнании; бой на паузе, «Остаться» возвращает волну, «Выйти из охоты» завершает охоту побегом.
- `Victory`, `Defeat`, `Exited` — виден итоговый экран: результат, число пройденных волн и оба ресурса из `ResourceWallet` (`Value` и `RelicValue`).
- `Expelled` — итоговый экран «ИЗГНАНИЕ»: подсказка `hunt.result.expelled_hint`, пройденные волны и одна кнопка «В главное меню»; строка ресурсов пустая, потому что добыча изгнаннику не начисляется.
- Побег из боя показывает в подзаголовке `hunt.result.shame_next`, охота под действующим «Позором» — `hunt.result.shame_applied`.
- На итоговом экране одна кнопка: «В племя» (`TribeRequested`) или «В главное меню» после изгнания (`MenuRequested`). Её обрабатывает `HuntSceneFlow`: загружает `Tribe` или `MainMenu`, а `GameplayBootstrap` перед следующей охотой очищает ECS-мир от сущностей прошлой охоты через `HuntWorldCleaner`. Сущность прогресса забега под очистку не попадает.
- На экране поражения пройденными считаются волны до текущей; в остальных случаях `WaveNumber` уже засчитан. Значение ограничено диапазоном `0…TotalWaves`.
- Остальные фазы — экраны скрыты.
- Кнопки не меняют состояние напрямую: они выставляют `HuntState.StartRequested`, `HuntState.RestartRequested`, `HuntState.ContinueRequested`, `HuntState.ExitRequested`, `HuntState.TribeRequested` или `HuntState.MenuRequested`, а переход выполняет `HuntStateSystem` либо `HuntSceneFlow`.
- Клики обрабатываются **без uGUI-событий**: система проверяет `RectTransformUtility.RectangleContainsScreenPoint` для кнопки или карточки и по нажатию ЛКМ ставит request. Причина: в этой сцене `EventSystem` и `InputSystemUIInputModule` создаются, ручной рейкаст находит `Button`, но pointer-события до элемента не доходят (нет даже подсветки при наведении).
- Подсветка кнопок и карточек тоже своя: цвет `Image` меняется при наведении.
- Space и Enter подтверждают стартовый и итоговый экраны; карточку улучшения можно выбрать клавишами 1–3 (включая цифровой блок). На экране решения Space и Enter означают «остаться».
- После показа экрана действует пауза `ConfirmGuardSeconds` (0.3 с), чтобы клик по окну Game view не запускал охоту и не выбирал карточку.
- `HuntStateSystem` обрабатывает `PlayerInput.ExitPressed` как `ExitRequested`. Esc на экране выбора и между волнами завершает охоту, а во время волны открывает подтверждение `EscapeConfirm`: повторный Esc на нём означает «выйти из охоты».
- Диагностика: один раз печатаются `[HuntUI] EventSystem=..., модуль=...` и `[HuntUI] canvas: ...`; на клик по кнопке — `[HuntUI] клик: попаданий рейкаста=..., верхний=..., над кнопкой=...`; выбор улучшения — `[HuntUI] улучшение: <название>`; решение между волнами — `[HuntUI] решение: остаться` / `[HuntUI] решение: выйти`; источник запроса логируется как `кнопка` или `ввод`.

### 5.3 Статусная строка

- Текст `HuntStatus` закреплён в правом верхнем углу канваса с отступом 24 px.
- Формат: `Волна N/M    Припасы: K  Реликвии: R` (ключ `hunt.status` в `translations.json`); в фазе выбора и на зачистке показывается номер текущей/будущей волны.
- Строка видна в `UpgradeSelection`, `BetweenWaves`, `EscapeConfirm`, `WaveActive` и `WaveCleared`, скрыта на стартовом и итоговом экранах.
- Оба ресурса читаются из синглтона `ResourceWallet` (`Value` и `RelicValue`), текст обновляется только при изменении значений.
- Номер волны берётся из `PendingWaveNumber` на экране выбора и из `WaveNumber` в бою. Поведение совпадает с `HuntLogSystem`.

### 5.4 Отладочный старт с выбранной волны

Строка лежит в префабе `HuntStartScreen` и включается только там, где выполняется `Application.isEditor || Debug.isDebugBuild`: в релизной сборке `HuntScreenSystem` выключает `DebugWaveRow`, а `GameplayBootstrap` не добавляет компонент `DebugStartWave`.

- `DebugWaveRow` занимает полосу `0.22…0.78` по ширине и `0.03…0.12` по высоте панели: снизу от кнопки «Начать охоту», поэтому клики по ним не пересекаются.
- Подпись: `Отладочный старт: волна N из M · улучшений: K`, где `K = N − 1` — столько экранов выбора будет показано. Первая волна означает обычный старт с выбором улучшения.
- Кнопки `−` и `+` меняют `DebugStartWave.Wave` в диапазоне `1…TotalWaves` через `ChangeDebugWave` и пишут в лог `[HuntUI] отладочный старт: волна N`.
- Клик по строке обрабатывается той же геометрией, что и остальные кнопки (`IsPointerOver` + `Mouse.current.leftButton.wasPressedThisFrame`) и с той же паузой `ConfirmGuardSeconds` после показа экрана.
- Значение на старте берётся из компонента охоты: `HuntStateSystem.TryBeginDebugWave` читает `DebugStartWave.Wave` и открывает цепочку экранов выбора — по одному за каждую пропущенную волну. Игрок сам выбирает карточку на каждом экране, после последнего начинается выбранная волна. Значение переживает рестарт с итогового экрана.
- При первом показе строки в лог один раз пишется `[HuntUI] отладочный старт: волна N из M, улучшений K, компонент=True` — по этой записи отладочный старт проверяется в development-сборке.

---

## 6. Ассеты

| Ассет | Путь | Параметры |
|---|---|---|
| Спрайт игрока | `Art/Placeholder/Player_Berserker.png` | 16×16, PPU 16, Point, без сжатия |
| Спрайт земли | `Art/Placeholder/Ground_Tile.png` | 16×16, Repeat, Tiled |
| Спрайт манекена | `Art/Placeholder/Enemy_TrainingDummy.png` | 16×16, PPU 16, Point, без сжатия |
| Спрайт спринтера | `Art/Placeholder/Enemy_Sprinter.png` | 16×16, PPU 16, Point, без сжатия |
| Спрайт босса | `Art/Placeholder/Enemy_Boss.png` | 32×32, PPU 16, Point, без сжатия |
| Белый спрайт UI | `Art/Placeholder/UI_White.png` | 4×4, PPU 100, Point, без сжатия, Full Rect |
| Prefab игрока | `Prefabs/Views/Player_Berserker.prefab` | `SpriteRenderer`, sorting order 0 |
| Prefab манекена | `Prefabs/Views/TrainingDummy.prefab` | `SpriteRenderer`, sorting order 0 |
| Prefab спринтера | `Prefabs/Views/Enemy_Sprinter.prefab` | `SpriteRenderer`, sorting order 0 |
| Prefab босса | `Prefabs/Views/Enemy_Boss.prefab` | `SpriteRenderer`, sorting order 0 |
| Реестр view | `Config/ViewPrefabRegistry.asset` | Индекс = `ViewId` |
| Реестр окон охоты | `Config/HuntScreenPrefabRegistry.asset` | Ссылки на 5 префабов окон |
| Спрайты окон охоты | `Images/UI/Gameplay/*.png` | `game_menu_background` — фон, `game_menu_background_hr` — рамка, `game_menu_button_1_hr` и `game_menu_button_3_hr` — кнопки |
| Фон Племени | `Images/UI/Tribe/camp_base_empty_1.1.png` | Фон сцены поселения без встроенных зданий |
| Здания Племени | `Images/UI/Tribe/*` | `wall_door`, `cliff_door`, `firepit_border`, `huts/hut1`, `chief_hut`, `priest_hut`, `shaman_hut`, `wolf_hut` — спрайты кнопок-зданий |
| Стартовый экран | `Prefabs/UI/Gameplay/HuntStartScreen.prefab` | `HuntStartScreenView`, отладочная строка |
| Итоговый экран | `Prefabs/UI/Gameplay/HuntResultScreen.prefab` | `HuntResultScreenView`, две кнопки |
| Выбор улучшения | `Prefabs/UI/Gameplay/HuntUpgradeScreen.prefab` | `HuntUpgradeScreenView`, 3 вложенные карточки |
| Карточка улучшения | `Prefabs/UI/Gameplay/HuntUpgradeCard.prefab` | `HuntUpgradeCardView` |
| Решение между волнами | `Prefabs/UI/Gameplay/HuntDecisionScreen.prefab` | `HuntDecisionScreenView` |
| Статусная строка | `Prefabs/UI/Gameplay/HuntStatus.prefab` | `HuntStatusView` |
| Input Actions | `Input/HunterInputActions.inputactions` | Карта `Hunter` |
| Переводы интерфейса | `Resources/translations.json` | Языки `ru`/`en`, ключи и значения |

Игровые спрайты — временные пиксельные заглушки. Портреты четырёх персонажей хранятся в `Images/UI/Characters`; мировой спрайт игрока — `Art/Placeholder/Player_Berserker.png`; снежный зверь, стрелок, снаряд, ресурс и лечение используют `TrainingDummy.prefab` с tint/scale, отдельные prefab-ы есть у спринтера и босса. В проекте нет авторских sprite-sheet-ов частиц: телеграф спринтера меняет цвет, а круги радиусов создаются процедурно для диагностики. При замене арта нужно сохранить прозрачность, Point-фильтр и соответствующий PPU, назначить новые спрайты в prefab-ах и проверить масштаб в сцене.

`TrainingDummy.prefab` и его спрайт остались как заглушка для view-слотов 1–5; отдельной сущности тренировочного манекена в игре больше нет.

---

## 7. Отладочные индикаторы радиусов

Файл: `Assets/Hunter/Scripts/Presentation/Diagnostics/RangeIndicatorOverlay.cs`  
Атрибут: `[DefaultExecutionOrder(210)]`

Слой работает только в редакторе и development-сборках: `PresentationBootstrap` добавляет компонент на объект `Gameplay` в `Start`, если выполняется `Application.isEditor || Debug.isDebugBuild`. В релизной сборке индикаторов нет.

Что рисуется полупрозрачными кольцами:

| Цвет | Что показывает |
|---|---|
| Оранжевый | радиус обычной атаки игрока (`AttackStats.Range`) |
| Голубой | радиус способности «раскрутка» (`Ability.Radius`) |
| Белый (ярче) | радиус столкновения игрока (`CollisionRadius`) |
| Красный | дистанция удара ближнего боя и босса: `Range + радиус врага + радиус игрока` |
| Оранжевый (тусклый) | дистанция стрельбы северного стрелка (`AttackStats.Range` по центрам) |
| Голубой (тусклый) | максимальная дистанция рывка спринтера (`ChargeAttack.MaxRange`) |
| Белый (тусклый) | радиусы столкновений врагов |

Круги повторяют фактические проверки систем: ближний бой и босс прибавляют радиусы участников, стрелок стреляет по центру цели, спринтер начинает рывок с `MaxRange`. Поэтому по кольцу видно реальную дистанцию, с которой враг достаёт игрока.

Устройство: кольцо один раз рисуется в `Texture2D` 128×128 и упаковывается в `Sprite`; `SpriteRenderer`-ы переиспользуются из пула, поэтому новые `GameObject` создаются только при росте числа сущностей. `F1` скрывает и снова показывает слой. Слой только читает ECS и не влияет на симуляцию. Во время замеров производительности его лучше выключить: полупрозрачные кольца добавляют overdraw.

---

## 8. Показ коллайдеров ближних ударов

Файл: `Assets/Hunter/Scripts/Presentation/Views/MeleeAttackVisualSystem.cs`  
Группа: `PresentationSystemGroup`

В отличие от отладочных колец (раздел 7), этот слой — игровой фидбек и работает **и в релизной сборке**.

- Система читает буфер `MeleeAttackEffects` и на каждое событие показывает круг ровно того радиуса, по которому боевая система решала, кто попал под удар. Это не «радиус атаки из инспектора», а фактический коллайдер удара.
- Цвет: тёплый жёлтый `1, 0.78, 0.3` — удар игрока, красный `1, 0.28, 0.24` — удар врага или босса.
- Круг — процедурный спрайт-диск 128×128: слабая заливка `FillAlpha = 0.16` и яркий край `RimAlpha = 0.65`, поэтому видно и площадь, и границу.
- `sortingOrder = -1`: круг лежит выше земли (-100), но ниже бойцов (0), поэтому не закрывает персонажей.
- Прозрачность линейно гаснет за `MeleeEffectDefaults.Duration` (0.22 с), после чего объект возвращается в пул. Новые `GameObject` создаются только при росте числа одновременных ударов.
- Буфер очищается каждый кадр в конце обработки; при отсутствии синглтона система просто ничего не рисует.
- Слой только читает ECS и не влияет на симуляцию.

---

## 9. Оснастка сцены

В `Gameplay.unity` на объекте `Gameplay` назначены:

- `GameplayBootstrap` — параметры арены и игрока;
- `PresentationBootstrap` — `ViewPrefabRegistry`, `Gameplay/Views` и `HuntScreenPrefabRegistry`;
- `InputBridge` — `HunterInputActions` и `Main Camera`;
- `HuntSceneFlow` — загрузка `Tribe` по флагу `HuntState.TribeRequested` и `MainMenu` по флагу `HuntState.MenuRequested`.

На объекте `HUD` у `HudController` назначены обе `Image`-полосы. Текст здоровья и полоса босса в сцене не хранятся: их создаёт `HudController` в `Awake`.

Стартовый экран, экран выбора улучшения, экран решения между волнами, итоговый экран и статусная строка хранятся в префабах `Prefabs/UI/Gameplay`: в сцене их нет, `HuntScreenSystem` создаёт канвас `HuntScreens` вместе с `EventSystem` и инстанцирует нужные префабы. Отдельные объекты под них в сцене не нужны.

### Особенность редактора

Если назначать ссылку на только что созданный ассет через `SerializedObject` сразу после `AssetDatabase.CreateAsset`/`ImportAsset`, в сцене может сохраниться `fileID: 0`. После сохранения ассета ссылку нужно назначить повторно и сохранить сцену. Проверка: в YAML сцены у поля должен быть реальный `fileID` и `guid`, а не `{fileID: 0}`.

---

## 10. Главное меню

Сцена: `Assets/Hunter/Scenes/MainMenu.unity`  
Префаб: `Assets/Hunter/Prefabs/UI/MainMenu.prefab`  
Контроллеры: `Assets/Hunter/Scripts/Presentation/Menu/MainMenuController.cs`, `SettingsPanelController.cs`, `CharacterSelectScreenController.cs`, `CharacterSlotCardView.cs`, `CharacterNameScreenController.cs`, `LoadGameScreenController.cs`, `LoadSlotCardView.cs`  
Настройки: `Assets/Hunter/Scripts/Presentation/Menu/GameSettings.cs`, `GameSettingsData.cs`  
Прогресс забега: `Assets/Hunter/Scripts/Presentation/Progress/RunSession.cs`, `RunSaveSystem.cs`  
Переводы: `Assets/Hunter/Resources/translations.json`, `Assets/Hunter/Scripts/Presentation/UI/Localization/LocalizedText.cs`

Меню — отдельная сцена, которая открывается первой. Вёрстка лежит в префабе, поэтому заголовок, подписи и положение кнопок можно менять в редакторе без правки кода; `MainMenuController` только подписывается на `Button.onClick`.

| Кнопка | Поведение |
|---|---|
| «Новая игра» | открывает экран выбора персонажа `CharacterSelectScreen`, после выбора — окно имени `CharacterNameScreen` |
| «Загрузить игру» | открывает окно четырёх слотов `LoadGameScreen`; активна только при наличии целого сейва |
| «Настройки» | открывает окно `SettingsPanel` (`SettingsPanelController.Show`) |
| «Выход» | `Application.Quit()`; в редакторе `EditorApplication.isPlaying = false` |

`MainMenuController.Awake` создаёт экран выбора персонажа и окна имени и загрузки из префабов выключенными и вызывает `ClearHuntWorld`: удаляет сущности с `HuntState`, `ArenaBounds`, `ResourceWallet`, `DamageRequests`, `MeleeAttackEffects`, `PlayerTag`, `EnemyTag`, `ProjectileTag` или `PickupTag`. ECS-мир переживает смену сцены, поэтому без очистки `GameplayBootstrap` при следующем входе создал бы второй комплект сущностей. Сущность прогресса забега (`RunStateTag`) под очистку не попадает. Настройки и язык читаются раньше — в `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` метода `GameSettings.LoadOnStartup` (`Load` + `ApplySavedDisplay`), поэтому первый кадр меню уже на нужном языке и с сохранённой громкостью.

`EventSystem` сцены использует `InputSystemUIInputModule` с действиями `UI/Point`, `UI/Click`, `UI/Navigate`, `UI/Submit`, `UI/Cancel` из `Assets/Settings/InputSystem_Actions.inputactions`, поэтому клики и навигация по кнопкам работают через штатные uGUI-события.

Возврат из охоты: на итоговом экране одна кнопка — «В племя». Она ставит `HuntState.TribeRequested`, `HuntSceneFlow` на объекте `Gameplay` загружает `Tribe`. Esc и кнопка «Выйти из охоты» ведут на экран «ОХОТА ЗАВЕРШЕНА», откуда можно уйти в Племя; побег во время волны добавляет «Позор племени», а повторный побег с ним завершает забег изгнанием — тогда кнопка на итоговом экране называется «В главное меню» и грузит `MainMenu`, а файл сохранения уже удалён.

### 10.0. Выбор персонажа, окна имени и загрузки

| Префаб | Компонент | Содержимое |
|---|---|---|
| `Prefabs/UI/CharacterSelectScreen.prefab` | `CharacterSelectScreenController` + четыре `CharacterSlotCardView` | заголовок, подсказка, четыре карточки персонажей и кнопка «Назад» |
| `Prefabs/UI/CharacterNameScreen.prefab` | `CharacterNameScreenController` | заголовок, `InputField` с подсказкой, строка состояния и кнопки «Начать» / «Отмена» |
| `Prefabs/UI/LoadGameScreen.prefab` | `LoadGameScreenController` + четыре `LoadSlotCardView` | заголовок, подсказка режима, четыре карточки слотов, «Закрыть» и панель подтверждения замены |

- Каталог персонажей — `Core/CharacterCatalog` и `CharacterDefinition`: порядок карточек, ключи локализации и флаг доступности. Сейчас открыт только Берсерк; Охотник с копьём, Охотник с луком и Шаман-охотник показаны притушенными с подписью «Скоро» и не реагируют на нажатие. Карточки заполняет `CharacterSlotCardView.SetContent`, тексты берутся из `translations.json` по ключам `character.*`. Под портретом стоят имя и конкретные бонусы персонажа (ключи `character.*.role`), а не абстрактная роль. Над подписями стоит портрет: пока это пиксельные заглушки из `Images/UI/Characters` (отдельный файл на персонажа), назначенные прямо в префабе.
- Выбранный персонаж запоминается в `MainMenuController`, проходит через окно имени и попадает в `RunSnapshot.CharacterId` (формат сохранения 6). Старые сохранения версий 1–5 читаются как Берсерк, неизвестный идентификатор тоже заменяется Берсерком через `CharacterCatalog.Normalize`.
- Esc и «Назад» на выборе персонажа возвращают в главное меню, Esc и «Отмена» в окне имени — назад к выбору персонажа. Имя нормализуется `CharacterNameRules.Normalize`, проверяется по длине 1–16 и на уникальность среди сейвов; занятое имя показывает подсказку и блокирует «Начать».
- Подтверждённое имя создаёт забег в первом свободном слоте (`RunSession.StartNewRun(name, characterId, slotIndex)`) и сразу загружает `Gameplay` — первая охота проходит без Племени. Если слотов нет, окно загрузки открывается в режиме замены и просит подтвердить перезапись; выбор персонажа сохраняется и для заменяемого слота.
- Карточка слота показывает имя, номер охоты и локальное время сохранения; пустой слот неактивен, повреждённый подписан отдельно и доступен только для замены.
- Загрузка слота применяет снимок к ECS (`RunStateFactory.Replace`) и ведёт в `Tribe`.

`ViewSyncSystem.Initialize` при смене корня представлений забывает объекты прошлой сцены, а освобождение уничтоженных представлений пропускает `Instance == null`: иначе повторный вход в охоту падал бы на `MissingReferenceException`.

### 10.1 Окно настроек

Иерархия внутри префаба:

```
SettingsPanel (Image, затемнение на весь экран, выключен по умолчанию, SettingsPanelController)
  Window (Image, панель 1120×900 по центру)
    Title «НАСТРОЙКИ»
    ResolutionLabel + ResolutionDropdown
    ScreenModeLabel + ScreenModeDropdown
    LanguageLabel + LanguageDropdown
    MasterVolumeLabel + MasterVolumeSlider + MasterVolumeValue
    MusicVolumeLabel + MusicVolumeSlider + MusicVolumeValue
    SfxVolumeLabel + SfxVolumeSlider + SfxVolumeValue
    AutoAttackToggle «Автоматическая атака»
    CloseButton «Закрыть»
```

- Списки и ползунки собраны из `DefaultControls.CreateDropdown`/`CreateSlider`. Внешний вид панели настроен в сцене `MainMenu` через overrides префаба: фон окна — `main_menu_background_full_hr.png`, ползунки — `Slider_hr` (дорожка), `Slider_axis_hr` (заполнение) и `slider_lever_hr` (ручка). Правки внешнего вида и расположения удобнее делать в сцене, не пересобирая префаб.
- `SettingsPanel` выключен в префабе, поэтому `Awake` контроллера выполняется при первом открытии. `Show` включает объект, пересобирает список разрешений и заполняет элементы сохранёнными значениями через `SetValueWithoutNotify`.
- Список разрешений: `Screen.resolutions` (при пустом ответе — запасной набор 720p…4K) плюс текущее разрешение, по возрастанию; текущее помечается суффиксом из ключа `settings.resolution.current` («· текущее» / «· current»).
- Список языков строится из `LocalizationService.Languages`; подписи — `nativeName` из `translations.json` («Русский», «English») и от текущего языка не зависят.
- Режимы окна: «Оконный» → `FullScreenMode.Windowed`, «Оконный без рамки» → `FullScreenMode.FullScreenWindow`, «Полноэкранный» → `FullScreenMode.ExclusiveFullScreen`. Подписи берутся из ключей `settings.screen_mode.*`.
- Изменение разрешения или режима сразу вызывает `Screen.SetResolution`; изменение общей громкости — `AudioListener.volume`. Музыка и звуки в MVP только сохраняются: аудиоисточников в игре нет.
- Галочка «Автоматическая атака» (`AutoAttackToggle`) включает и выключает `GameSettings.AutoAttack`. Значение сохраняется в `settings.json` и читается в `InputBridge` каждый кадр, поэтому следующая охота сразу идёт с выбранным режимом; настройки открываются только из меню, поэтому во время охоты переключить режим нельзя.
- Смена языка в списке сразу вызывает `LocalizationService.SetLanguage`: все подписи с `LocalizedText` и тексты экранов охоты перерисовываются без перезагрузки сцены. Подписи самого окна (режимы, пометка текущего разрешения) пересобираются в следующем кадре через `_labelsRefreshRequested`, потому что менять содержимое `Dropdown` из его же обработчика нельзя.
- Закрытие — кнопка «Закрыть» или Esc (`Keyboard.current.escapeKey`). Режим, разрешение и язык сохраняются сразу, громкость и автоатака — при закрытии окна и в `OnApplicationQuit`; значения пишутся в файл `Saves/settings.json` (раздел 10.2) и переживают перезапуск.
- В редакторе `Screen.SetResolution` не меняет разрешение Game View, поэтому полноэкранный режим и выбор разрешения проверяются только в сборке.

### 10.2 Локализация и сохранение настроек

Переводы: `Assets/Hunter/Resources/translations.json`  
Разбор: `Assets/Hunter/Scripts/Core/Localization/LocalizationTable.cs`, `LocalizationService.cs` (`Hunter.Core`)  
Компонент подписи: `Assets/Hunter/Scripts/Presentation/UI/Localization/LocalizedText.cs`  
Пакет сохранения: `com.zeph1rr.zeph1rrgamebase` (`Packages/manifest.json`, пин на коммит)

`translations.json` — единственный источник текстов интерфейса:

```json
{
  "languages": [
    { "code": "ru", "nativeName": "Русский" },
    { "code": "en", "nativeName": "English" }
  ],
  "entries": [
    { "key": "menu.new_game", "values": ["Новая игра", "New Game"] }
  ]
}
```

- `values` идут в том же порядке, что `languages`; количество значений должно совпадать с числом языков. `LocalizationTable.FromJson` пишет ошибку и пропускает строку с неверным числом значений, повтором ключа или без ключа.
- Одинаковые слова всегда используют один общий ключ: «Настройки» — `menu.settings` и `settings.title`, «Выход» — `menu.exit`, «Закрыть» — `common.close`. Дублировать перевод под разными ключами нельзя.
- Заголовки, набранные прописными, не получают отдельный ключ: у `LocalizedText` есть флаг `_uppercase`, который применяет `ToUpperInvariant`. Поэтому «ОХОТА» и «HUNT» — это один ключ `common.hunt`.
- `LocalizationService` читает `Resources.Load<TextAsset>("translations")`, хранит текущий код языка и событие `LanguageChanged`. Если для языка значения нет, берётся английский (`FallbackLanguageCode = "en"`); отсутствующий ключ возвращается как есть и пишется в консоль, чтобы пропуск был виден.
- Язык по умолчанию: `Application.systemLanguage`; если системного языка нет в файле переводов (например, немецкий), выбирается английский. Сохранённый в настройках язык имеет приоритет над системным.
- Статика `LocalizationService` сбрасывается в `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`: в проекте выключена доменная перезагрузка, иначе подписки прошлой Play Mode остались бы в событии.
- `LocalizedText` живёт на объекте `Text`, подписывается на `LanguageChanged` в `OnEnable` и снимает подписку в `OnDisable`; `SetKey` позволяет выставить ключ из кода. В префабах `MainMenu`, окон охоты, окон имени и загрузки и `Tribe` ключи уже расставлены.
- Ключи улучшений хранит `UpgradeCatalog`, а текст карточек `HuntScreenSystem` получает через `LocalizationService.Get(TitleKey/DescriptionKey)`.

Настройки: `Assets/Hunter/Scripts/Presentation/Menu/GameSettings.cs`, `GameSettingsData.cs`.

- Значения хранятся в `persistentDataPath/Saves/settings.json` через `JsonSaveLoadSystem` из `Zeph1rrGameBase`; `PlayerPrefs` больше не используется. `GameSettings.SaveFilePath` возвращает полный путь для диагностики.
- Формат файла: `masterVolume`, `musicVolume`, `sfxVolume` (0…1), `screenMode` (значение `ScreenModeOption`), `resolutionWidth`, `resolutionHeight` (0 — разрешение не сохранялось), `languageCode`, `autoAttack`.
- `SetDisplay` и `SetLanguage` пишут файл сразу, `SetMasterVolume`/`SetMusicVolume`/`SetSfxVolume`/`SetAutoAttack` только помечают изменение, а `Flush` записывает его при закрытии окна настроек и в `OnApplicationQuit`.
- Если файла нет или он не разобрался, берутся значения по умолчанию: громкости 100 %/80 %/100 %, оконный без рамки, системный язык или английский.
- Настройки читаются до загрузки сцены; сохранённое разрешение сразу применяется через `Screen.SetResolution`.

### 10.3 Загрузочный экран

Сервис переходов: `Assets/Hunter/Scripts/Presentation/UI/SceneLoader.cs`
Экран: `Assets/Hunter/Scripts/Presentation/UI/LoadingScreenView.cs`, префаб `Assets/Hunter/Resources/UI/LoadingScreen.prefab`

- Все переходы между сценами идут через `SceneLoader.Load(SceneNames.*)`: `MainMenuController`, `TribeController` и `HuntSceneFlow` больше не вызывают `SceneManager.LoadScene` напрямую.
- `SceneLoader` читает префаб через `Resources.Load<LoadingScreenView>("UI/LoadingScreen")`, инстанцирует его и вызывает `DontDestroyOnLoad`, поэтому экран переживает смену сцены. Повторный `Load` во время загрузки игнорируется, а статический флаг сбрасывается в `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`, потому что доменная перезагрузка в проекте выключена.
- `LoadingScreenView` показывает арт `Images/UI/background_ork.png` на весь экран и подпись `common.loading` («Загрузка…» / «Loading…») в правом нижнем углу: `anchorMin`/`anchorMax` = `(1, 0)`, отступ 40 px справа и 30 px снизу, выравнивание `MiddleRight`. `AspectRatioFitter` в режиме `EnvelopeParent` обрезает края арта под пропорции экрана, поэтому фон заполняет окно любого размера.
- Порядок показа: затемнение 0.15 с, `SceneManager.LoadSceneAsync`, при необходимости пауза до 0.75 с минимального показа, затухание 0.25 с и уничтожение объекта. Канвас имеет `sortingOrder = 1000`, поэтому перекрывает HUD и меню.
- Если префаб не найден, сцена грузится сразу через `SceneManager.LoadScene`, чтобы игра не застряла; если сцены нет в Build Settings, пишется ошибка и экран гаснет.
- Префаб лежит в `Resources`, поэтому дополнительно регистрировать его в сценах не нужно: экран доступен из любой сцены.

### 10.4 Звук

Сервис: `Assets/Hunter/Scripts/Presentation/Audio/AudioService.cs`, постоянный объект — `AudioServiceHost.cs`  
Реестр клипов: `AudioCatalog.cs`, `AudioClipDefinition.cs`, идентификаторы — `AudioClipId.cs`  
Владельцы зацикленных треков: `AudioOwnerStack.cs`

- `AudioService` — единственная точка воспроизведения. При первом обращении создаёт объект `AudioService` с `DontDestroyOnLoad`: по два `AudioSource` на каналы музыки и эмбиента для кроссфейда и один для эффектов. Объект переживает смену сцен, поэтому фон не обрывается на переходах.
- API: `PlayMusic`/`StopMusic` (прямой запуск с кроссфейдом 1 с), `RequestMusic`/`ReleaseMusic` для музыки сцены, `PlaySfx` поверх зацикленных каналов, `RequestAmbient`/`ReleaseAmbient` и `StopAll`.
- Клипы лежат в `Assets/Hunter/Resources/Audio/...` в OGG Vorbis (48 кГц, стерео, около 4.25 МБ на все три); `AudioCatalog` хранит путь, базовую громкость и усиление (`AudioClipDefinition`), грузит через `Resources.Load` и кэширует. Зарегистрированы: `AmbientCampfire` → `Audio/Sounds/Ambient/Campfire` (громкость 1.0, усиление +28 дБ), `MusicMainMenu` → `Audio/Music/MainMenu` и `MusicGameplay` → `Audio/Music/Gameplay` (громкость 1.0, без усиления). Импорт: `compressionFormat` Vorbis, качество 0.7; музыка — `CompressedInMemory`, костёр — `DecompressOnLoad` (иначе `GetData` не отдаст сэмплы для усиления), `preloadAudioData` включён.
- `AudioSource.volume` не поднимается выше 1, а запись костра очень тихая (RMS около −51 дБ против −16…−22 дБ у музыки). Поэтому `AudioClipDefinition.BoostDecibels` задаёт усиление: `AudioCatalog` один раз создаёт копию клипа через `AudioClip.Create`, умножает сэмплы на усиление и прогоняет их через мягкий лимитер (порог 0.7, потолок 0.98, `tanh` выше порога). Костёр усиливается на 28 дБ: RMS становится около −26.7 дБ, пики — −0.2 дБ, лимитер задевает меньше 0.1 % сэмплов. Копия занимает около 8.5 МБ и уничтожается при сбросе статики. Если данные клипа прочитать нельзя (например, потоковый клип), звук играет как есть и пишется одно предупреждение.
- Каналы громкости: музыка и эмбиент используют `GameSettings.MusicVolume`, эффекты — `SfxVolume`; общая громкость остаётся на `AudioListener.volume`. Громкости применяются каждый кадр, поэтому ползунки действуют сразу, без перезапуска звука.
- Музыка — запросы владельцев: `MainMenuController` просит `MusicMainMenu` на время жизни меню, `HuntSceneFlow` просит `MusicGameplay` на время сцены `Gameplay`. Побеждает последний живой запрос, одинаковый трек не перезапускается. Загрузочный экран музыку не переключает: во время загрузки доигрывает трек прошлой сцены, новый включается после появления сцены. В племени музыки нет, поэтому трек гаснет за 1 с.
- Эмбиент — тоже запросы владельцев: `LoadingScreenView` просит костёр на время показа, `MainMenuController` — на время жизни меню. Поэтому «меню → загрузка → меню» идёт без щелчка, а после ухода из меню костёр гаснет за 0.6 с. В племени и охоте эмбиента нет.
- `GameSettings.Load` передаёт громкости в `AudioService`, а `SetMusicVolume`/`SetSfxVolume` применяют их на лету; формат `settings.json` не менялся.
- `AudioService`, `AudioCatalog` и `AudioOwnerStack` сбрасывают статику в `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`: доменная перезагрузка в проекте выключена.
- Тесты: `Assets/Hunter/Tests/EditMode/AudioTests.cs` проверяют полноту реестра (включая музыку) и порядок владельцев.

---

## 11. Племя

Сцена: `Assets/Hunter/Scenes/Tribe.unity`  
Префаб: `Assets/Hunter/Prefabs/UI/Tribe.prefab`  
Контроллер: `Assets/Hunter/Scripts/Presentation/Tribe/TribeController.cs`

Сцена собрана копированием `MainMenu.unity`: та же ортографическая камера и `EventSystem` с `InputSystemUIInputModule`. Отличие — вместо префаба меню в корне стоит `Tribe.prefab`, а сцена зарегистрирована третьей в `EditorBuildSettings`.

```
Tribe (Canvas, CanvasScaler, GraphicRaycaster, TribeController)
  Background      — арт поселения: Images/UI/Tribe/camp_base_empty_1.1.png
  Title           — ключ tribe.title
  Hunter          — «Охотник: <имя>», заполняет контроллер из RunProgress
  Resources       — панель ресурсов в правом верхнем углу
    SuppliesIcon  — спрайт Eat.png
    SuppliesCount — припасы текущего забега
    RelicsIcon    — спрайт Fur.png
    RelicsCount   — реликвии текущего забега
  Buildings       — слой на весь экран, здания стоят прямо на фоне
    VillageGate   — спрайт wall_door
    RockGate      — спрайт cliff_door
    GreatCampfire — спрайт firepit_border
    HunterTent    — спрайт huts/hut1
    ChiefTent     — спрайт chief_hut, появляется после двух охот
    PriestessTent — спрайт priest_hut, появляется после постройки
    ShamanTent    — спрайт shaman_hut, появляется после постройки
    Kennels       — спрайт wolf_hut, появляется после постройки
  BuildingCard    — выключенная модальная карточка
    Overlay
    Panel
      CardTitle       — название здания
      CardDescription — описание здания
      CardRows        — список строк (задание и проекты вождя, улучшения жрицы, статистика охотника или варианты события костра)
      CardRowTemplate — неактивный образец строки: Image + Button + Text + TribeCardRow
      CardStatus      — номер охоты, ресурсы, лимит строительства, активный бафф или ошибка сейва
      ActionButton    — «Выйти на охоту» / «Сохранить и выйти», скрыта для заглушек
      CloseButton     — ключ common.close
```

- Кнопка здания — это один `Image` (он же слот под спрайт) с `Button` и `TribeBuildingButton`; подписи и панели нет, название показывает карточка. Положение и размер кнопок задаются в редакторе и кодом не используются.
- `TribeController.Start` читает снимок забега через `RunStateFactory.CreateSnapshot`; если сущности забега нет (сцена открыта напрямую в редакторе), имя показывается как «—», а в углу остаются нули.
- Панель `Resources` в правом верхнем углу показывает припасы и реликвии текущего забега: маленькая иконка и число рядом. Декоративная подложка сделана из белого спрайта с прозрачностью; иконки — `Images/UI/Eat.png` (мясо) и `Images/UI/Fur.png` (шкура). Числа заполняет `TribeController.RefreshResourceCounters` из того же снимка, что и имя.
- Esc без открытой карточки открывает карточку Ворот в скале — ту же, что и клик по зданию, с кнопкой «Сохранить и выйти». Если карточка уже открыта, Esc её закрывает.
- Кнопки зданий подписываются в `OnEnable`, отписываются в `OnDisable`; нажатие открывает карточку, Esc и «Закрыть» её закрывают и снимают выбор.
- Ворота поселения дополнительно предупреждают о «Позоре племени» ключом `tribe.card.shame`: пока дебафф действует, следующая охота принесёт вдвое меньше ресурсов, а побег из боя во время неё завершит забег изгнанием.
- Действие карточки задаёт `TribeBuildingCatalog.GetAction`: Ворота поселения ведут в `Gameplay`, Ворота в скале вызывают `RunSession.TrySaveCurrentRun()` и при успехе грузят `MainMenu`, при ошибке показывают ключ `tribe.card.save_failed`; у Большого костра основной кнопки нет, варианты события — строки карточки.
- Видимость зданий: стартовые видны всегда, Шатёр вождя — после двух завершённых охот (`TribeBuildingRules.IsChiefTentUnlocked`), остальные проекты — только после постройки (`TribeBuildingRules.IsBuilt`). Невидимые кнопки выключаются в `RefreshBuildingButtons`.
- Шатёр вождя, Шатёр жрицы, Шатёр охотника и Большой костёр показывают список строк: контроллер создаёт копии неактивного `TribeCardRow`, расставляет их сверху вниз и растягивает описание и состояние так, чтобы список помещался между ними. Строка проекта вождя — «название — Припасы, Реликвии», строка жрицы — «название: описание · ур. N → N+1 — цена», строки охотника — «Пройдено охот: N», «Побед: V · Поражений: D», «Убито врагов: N · Боссов: B» и «Собрано Реликвий: R», строки костра — варианты ответа на событие. Недоступная строка выключается и получает подсказку `tribe.card.insufficient` или `tribe.card.build_limit`. Область строк — 860×190 из префаба, состояние под ней — высотой 66: в карточке не больше четырёх строк.
- Сюжетная цепочка вождя живёт в `TribeQuestCatalog.All` и `TribeQuestRules`. В карточке вождя состояние показывает название задания, прогресс и ресурсы, а описание здания заменяется описанием задания. Когда цель выполнена, над проектами появляется строка «Забрать награду»; награда начисляется в `RunProgress`, номер задания увеличивается, прогресс сбрасывается, и сейв пишется сразу. После последнего задания описание показывает `tribe.card.quests_done`.
- Шатёр охотника показывает только просмотр: пройдено охот, побед, поражений, убито врагов (включая боссов), убито боссов и собрано Реликвий. Бонусов за трофеи нет.
- События Большого костра живут в `CampfireEventCatalog.All` и `CampfireEventRules`. После каждой охоты, кроме первой, с шансом 30% выпадает событие; пока оно ждёт ответа, новое не появляется, а над костром горит дочерний `EventIndicator` (плейсхолдер `campfire_event.png`). В карточке описание здания заменяется описанием события, строки — вариантами ответа с ценой или наградой; вариант с нехваткой ресурсов выключается. Ответ применяет ресурсы, постоянное улучшение и временный бафф, снимает событие и сразу пишет сейв. В состоянии видны ресурсы и активный бафф (`tribe.card.campfire_buff`); без события — подсказка `tribe.card.campfire_idle`.
- Покупка улучшения, постройка проекта, получение награды и ответ на событие меняют ECS (`RunUpgradeLevelElement`, `RunBuilding`, `RunProgress`, `RunQuest`, `RunCampfire`), пишут сейв через `RunSession.TrySaveCurrentRun()` и перерисовывают сцену и карточку. Поэтому построенное здание появляется сразу, а цена следующего уровня обновляется без перезагрузки сцены.
- Шатёр шамана и Псарни после постройки показывают заглушки `tribe.card.shaman_tent_status` и `tribe.card.kennels_status` до следующих пунктов этапа 5.
- Смена языка перерисовывает имя и открытую карточку; заголовок сцены — `LocalizedText` с ключом `tribe.title`.
- Арт: фон поселения — `Images/UI/Tribe/camp_base_empty_1.1.png`, здания — `wall_door`, `cliff_door`, `firepit_border`, `huts/hut1`, `chief_hut`, `priest_hut`, `shaman_hut`, `wolf_hut`, иконки ресурсов — `Images/UI/Eat.png`, `Images/UI/Fur.png`. Спрайты, положение и размер кнопок задаются в редакторе и кодом не используются, поэтому здания можно переставлять и заменять арт без правки кода.
- Сцена не создаёт свою ECS-сущность прогресса: её создают меню (`RunSession`) и завершение охоты (`RunSaveSystem`); исключение — «Сохранить и выйти» через Ворота в скале, покупки жрицы, постройки вождя и ответы на события костра, после которых сейв пишется сразу.
