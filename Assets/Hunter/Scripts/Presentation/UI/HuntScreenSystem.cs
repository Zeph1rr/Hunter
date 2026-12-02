using Hunter.Core;
using Hunter.Core.Localization;
using Hunter.Gameplay.Components;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Стартовый экран, выбор улучшения, решение между волнами и экран итога охоты.
    /// Вёрстка лежит в prefab-ах из HuntScreenPrefabRegistry, система только показывает
    /// нужное окно и обновляет тексты.
    /// Только читает ECS и отправляет request-флаги в HuntState.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class HuntScreenSystem : SystemBase
    {
        private const string CanvasObjectName = "HuntScreens";
        private const string EventSystemObjectName = "EventSystem";

        private const string StartScreenLabel = "стартовый экран";
        private const string ResultScreenLabel = "итоговый экран";
        private const string UpgradeScreenLabel = "экран выбора улучшения";
        private const string DecisionScreenLabel = "экран решения между волнами";
        private const string StatusScreenLabel = "статусная строка";

        // Ключи файла переводов: сами тексты живут в Resources/translations.json.
        private const string VictoryTitleKey = "hunt.result.victory";
        private const string DefeatTitleKey = "hunt.result.defeat";
        private const string ExitTitleKey = "hunt.result.exited";
        private const string ExpelledTitleKey = "hunt.result.expelled";
        private const string ExpelledHintKey = "hunt.result.expelled_hint";
        private const string ShameAppliedKey = "hunt.result.shame_applied";
        private const string ShameNextKey = "hunt.result.shame_next";
        private const string ResultResourcesKey = "hunt.result.resources";
        private const string ResultWavesKey = "hunt.result.waves";
        private const string ResultTribeKey = "hunt.result.tribe";
        private const string ResultMenuKey = "hunt.result.menu";
        private const string TribeButtonMessage = "[HuntUI] кнопка: в племя";
        private const string MenuButtonMessage = "[HuntUI] кнопка: в главное меню";
        private const string MissingRegistryMessage =
            "HuntScreenSystem: не назначен HuntScreenPrefabRegistry, экраны охоты не будут показаны.";
        private const string MissingScreenPrefabFormat =
            "HuntScreenSystem: в HuntScreenPrefabRegistry не назначен prefab: {0}.";
        private const string MissingViewComponentFormat =
            "HuntScreenSystem: на объекте {0} нет компонента {1}.";
        private const string UiDiagnosticsFormat =
            "[HuntUI] EventSystem={0}, модуль={1}, клик мышью={2}, клавиатура={3}";
        private const string StartButtonMessage = "[HuntUI] кнопка: старт";
        private const string StartInputMessage = "[HuntUI] ввод: старт";
        private const string PointerDiagnosticsFormat =
            "[HuntUI] клик: попаданий рейкаста={0}, верхний={1}, над кнопкой={2}, точка=({3:0},{4:0})";
        private const string CanvasDiagnosticsFormat =
            "[HuntUI] canvas: режим={0}, порядок={1}, размер={2}x{3}, raycaster={4}";
        private const string NoHitName = "нет";
        private const string NoEventSystemMessage = "[HuntUI] диагностика: EventSystem.current отсутствует";
        private const string RaycasterOn = "вкл";
        private const string RaycasterOff = "выкл";

        private const string UpgradeSelectMessageFormat = "[HuntUI] улучшение: {0}";
        private const string UpgradeSelectFallbackFormat = "[HuntUI] улучшение: вариант {0}";
        private const string UpgradeHintKey = "hunt.upgrade.hint";
        private const string UpgradeDebugHintKey = "hunt.upgrade.debug_hint";
        private const string StatusKey = "hunt.status";

        private const string DecisionHintKey = "hunt.decision.hint";
        private const string DecisionTitleKey = "hunt.decision.title";
        private const string EscapeTitleKey = "hunt.escape.title";
        private const string EscapeHintKey = "hunt.escape.hint";
        private const string DecisionStayMessage = "[HuntUI] решение: остаться";
        private const string DecisionExitMessage = "[HuntUI] решение: выйти";

        // Отладочный старт с выбранной волны: есть только в редакторе и development-сборках.
        private const string DebugWaveLabelKey = "hunt.debug.start";
        private const string DebugWaveMessageFormat = "[HuntUI] отладочный старт: волна {0}";
        private const string DebugWaveAvailableFormat =
            "[HuntUI] отладочный старт: волна {0} из {1}, улучшений {2}, компонент={3}";

        private const int ScreenSortingOrder = 10;
        private const float ConfirmGuardSeconds = 0.3f;

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        private const float MatchWidthOrHeight = 0.5f;

        private HuntScreenPrefabRegistry _registry;
        private GameObject _canvasObject;
        private GameObject _eventSystemObject;
        private GameObject _startPanel;
        private GameObject _resultPanel;
        private GameObject _upgradePanel;
        private GameObject _decisionPanel;
        private HuntStartScreenView _startView;
        private HuntResultScreenView _resultView;
        private HuntUpgradeScreenView _upgradeView;
        private HuntDecisionScreenView _decisionView;
        private Text _statusText;
        private bool _debugWaveLogged;
        private EntityQuery _huntQuery;

        private float _startShownAt;
        private float _resultShownAt;
        private float _upgradeShownAt;
        private float _decisionShownAt;
        private bool _upgradePopulated;
        private int _populatedScreenWave = int.MinValue;
        private string _populatedLanguage = string.Empty;
        private HuntPhase _resultTitlePhase = (HuntPhase)(-1);
        private string _resultTitleLanguage = string.Empty;
        private LocalizedText _resultButtonLabel;
        private string _resultButtonKey = string.Empty;
        private LocalizedText _decisionTitle;
        private HuntPhase _decisionTitlePhase = (HuntPhase)(-1);
        private string _decisionTitleLanguage = string.Empty;
        private bool _diagnosticsLogged;
        private bool _uiUnavailable;

        /// <summary>Передаёт системе реестр prefab-ов экранов охоты.</summary>
        public void Initialize(HuntScreenPrefabRegistry registry)
        {
            _registry = registry;
        }

        protected override void OnCreate()
        {
            _huntQuery = GetEntityQuery(ComponentType.ReadWrite<HuntState>());
        }

        protected override void OnDestroy()
        {
            DestroyUi();
        }

        protected override void OnUpdate()
        {
            // Мир ECS переживает смену сцены, поэтому UI охоты создаётся только в Gameplay.
            if (SceneManager.GetActiveScene().name != SceneNames.Gameplay)
            {
                if (_canvasObject != null)
                {
                    DestroyUi();
                }

                _uiUnavailable = false;
                return;
            }

            if (_uiUnavailable)
            {
                return;
            }

            if (_canvasObject == null)
            {
                BuildUi();
            }

            if (_canvasObject == null)
            {
                return;
            }

            LogDiagnosticsOnce();

            if (!SystemAPI.TryGetSingleton<HuntState>(out var hunt))
            {
                // Пока bootstrap не создал HuntState, показываем стартовый экран.
                SetPanelsVisible(true, false, false, false);
                return;
            }

            var showStart = hunt.Phase == HuntPhase.Preparing;
            var showResult = hunt.Phase is HuntPhase.Victory or HuntPhase.Defeat
                or HuntPhase.Exited or HuntPhase.Expelled;
            var showUpgrade = hunt.Phase == HuntPhase.UpgradeSelection;
            var showDecision = hunt.Phase is HuntPhase.BetweenWaves or HuntPhase.EscapeConfirm;

            SetPanelsVisible(showStart, showResult, showUpgrade, showDecision);

            if (showResult)
            {
                UpdateResult(hunt);
            }

            if (showUpgrade)
            {
                UpdateUpgradePanel(hunt);
            }

            if (showDecision)
            {
                UpdateDecisionPanel(hunt);
            }

            if (showStart)
            {
                UpdateDebugWaveLabel(hunt);
            }

            UpdateStatus(hunt);
            HandleConfirmInput(showStart, showResult);
            HandleDebugWaveInput(showStart);
            HandleUpgradeInput(showUpgrade);
            HandleDecisionInput(showDecision);
        }

        /// <summary>
        /// Обрабатывает экран напрямую через Input System по геометрии кнопок.
        /// uGUI-события продублированы, но клики не зависят от EventSystem:
        /// в этой сцене модуль ввода не доставляет pointer-события.
        /// На итоговом экране одна кнопка: «В племя».
        /// </summary>
        private void HandleConfirmInput(bool showStart, bool showResult)
        {
            if (!showStart && !showResult)
            {
                return;
            }

            var startButton = _startView != null ? _startView.StartButton : null;
            var tribeButton = _resultView != null ? _resultView.TribeButton : null;

            var overStart = showStart && IsPointerOver(startButton);
            var overTribe = showResult && IsPointerOver(tribeButton);

            UpdateButtonTint(startButton, showStart, overStart);
            UpdateButtonTint(tribeButton, showResult, overTribe);

            var shownAt = showResult ? _resultShownAt : _startShownAt;
            if (UnityEngine.Time.unscaledTime - shownAt < ConfirmGuardSeconds)
            {
                return;
            }

            var clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

            if (clicked && overTribe)
            {
                LogPointerDiagnostics();
                RequestTribe();
                return;
            }

            if (clicked && overStart)
            {
                LogPointerDiagnostics();
                RequestStart(isButton: true);
                return;
            }

            if (!IsKeyboardConfirmPressed())
            {
                return;
            }

            if (showStart)
            {
                RequestStart(isButton: false);
            }
            else
            {
                RequestTribe();
            }
        }

        /// <summary>Курсор внутри прямоугольника кнопки на экране.</summary>
        private static bool IsPointerOver(RectTransform rect)
        {
            var mouse = Mouse.current;
            return rect != null &&
                   mouse != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(rect, mouse.position.ReadValue(), null);
        }

        /// <summary>Курсор внутри кнопки экрана; отсутствующая кнопка не перехватывает клик.</summary>
        private static bool IsPointerOver(HuntButtonView button)
        {
            return button != null && IsPointerOver(button.Rect);
        }

        /// <summary>Space и Enter подтверждают экран без мыши.</summary>
        private static bool IsKeyboardConfirmPressed()
        {
            var keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
        }

        /// <summary>Подсветка кнопки без uGUI-событий: цвет меняется по положению курсора.</summary>
        private static void UpdateButtonTint(HuntButtonView button, bool visible, bool hovered)
        {
            if (button == null || button.Image == null)
            {
                return;
            }

            var color = visible && hovered ? button.HoverColor : button.NormalColor;
            if (button.Image.color != color)
            {
                button.Image.color = color;
            }
        }

        /// <summary>
        /// Выбор карточки улучшения по геометрии, без uGUI-событий.
        /// Поддерживаются клик по карточке и клавиши 1–3.
        /// </summary>
        private void HandleUpgradeInput(bool showUpgrade)
        {
            if (!showUpgrade)
            {
                return;
            }

            var cards = _upgradeView != null ? _upgradeView.Cards : null;
            if (cards == null)
            {
                return;
            }

            var hovered = -1;
            for (var index = 0; index < cards.Length; index++)
            {
                if (cards[index] != null && IsPointerOver(cards[index].Rect))
                {
                    hovered = index;
                    break;
                }
            }

            for (var index = 0; index < cards.Length; index++)
            {
                UpdateCardTint(cards[index], index == hovered);
            }

            if (UnityEngine.Time.unscaledTime - _upgradeShownAt < ConfirmGuardSeconds)
            {
                return;
            }

            if (hovered >= 0 && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                RequestUpgrade(hovered);
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                RequestUpgrade(0);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                RequestUpgrade(1);
            }
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                RequestUpgrade(2);
            }
        }

        /// <summary>
        /// Выбор между «остаться» и «выйти»: клик по кнопке или Space/Enter для продолжения.
        /// Esc обрабатывается InputBridge и тоже завершает охоту.
        /// </summary>
        private void HandleDecisionInput(bool showDecision)
        {
            if (!showDecision)
            {
                return;
            }

            var stayButton = _decisionView != null ? _decisionView.StayButton : null;
            var exitButton = _decisionView != null ? _decisionView.ExitButton : null;

            var overStay = IsPointerOver(stayButton);
            var overExit = IsPointerOver(exitButton);

            UpdateButtonTint(stayButton, true, overStay);
            UpdateButtonTint(exitButton, true, overExit);

            if (UnityEngine.Time.unscaledTime - _decisionShownAt < ConfirmGuardSeconds)
            {
                return;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (overStay)
                {
                    RequestContinue();
                    return;
                }

                if (overExit)
                {
                    RequestExit();
                }

                return;
            }

            if (!IsKeyboardConfirmPressed())
            {
                return;
            }

            RequestContinue();
        }

        /// <summary>Подсветка карточки улучшения при наведении.</summary>
        private static void UpdateCardTint(HuntUpgradeCardView card, bool hovered)
        {
            if (card == null || card.Background == null)
            {
                return;
            }

            var color = hovered ? card.HoverColor : card.NormalColor;
            if (card.Background.color != color)
            {
                card.Background.color = color;
            }
        }

        /// <summary>Показывает выбранные варианты и номер будущей волны.</summary>
        private void UpdateUpgradePanel(HuntState hunt)
        {
            if (_upgradeView == null)
            {
                return;
            }

            if (_upgradeView.Hint != null)
            {
                // При отладочном старте экранов несколько: показываем прогресс выбора
                // и общее число улучшений за пропущенные волны.
                _upgradeView.Hint.text = hunt.UpgradeScreensLeft > 0
                    ? LocalizationService.Format(
                        UpgradeDebugHintKey,
                        hunt.UpgradeScreenWave,
                        hunt.UpgradeScreenWave + hunt.UpgradeScreensLeft - 1)
                    : LocalizationService.Format(UpgradeHintKey, hunt.PendingWaveNumber, hunt.TotalWaves);
            }

            if (_upgradePopulated &&
                _populatedScreenWave == hunt.UpgradeScreenWave &&
                string.Equals(_populatedLanguage, LocalizationService.Language))
            {
                return;
            }

            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            if (!EntityManager.HasBuffer<UpgradeChoices>(huntEntity))
            {
                return;
            }

            var choices = EntityManager.GetBuffer<UpgradeChoices>(huntEntity, true);
            if (choices.Length == 0)
            {
                return;
            }

            var cards = _upgradeView.Cards;
            if (cards == null)
            {
                return;
            }

            for (var index = 0; index < cards.Length; index++)
            {
                var card = cards[index];
                if (card == null)
                {
                    continue;
                }

                if (index < choices.Length)
                {
                    var definition = UpgradeCatalog.Get(choices[index].Id);
                    card.SetContent(
                        LocalizationService.Get(definition.TitleKey),
                        LocalizationService.Get(definition.DescriptionKey),
                        index + 1);
                }
                else
                {
                    card.Clear();
                }
            }

            _upgradePopulated = true;
            _populatedScreenWave = hunt.UpgradeScreenWave;
            _populatedLanguage = LocalizationService.Language;
        }

        /// <summary>
        /// Показывает пройденную волну или предупреждение о побеге из боя.
        /// </summary>
        private void UpdateDecisionPanel(HuntState hunt)
        {
            if (_decisionView == null || _decisionView.Hint == null)
            {
                return;
            }

            var isEscape = hunt.Phase == HuntPhase.EscapeConfirm;
            var value = isEscape
                ? LocalizationService.Get(EscapeHintKey)
                : LocalizationService.Format(DecisionHintKey, hunt.WaveNumber, hunt.TotalWaves);

            if (_decisionView.Hint.text != value)
            {
                _decisionView.Hint.text = value;
            }

            UpdateDecisionTitle(isEscape);
        }

        /// <summary>
        /// Заголовок экрана решения зависит от фазы: подтверждение побега или решение между волнами.
        /// </summary>
        private void UpdateDecisionTitle(bool isEscape)
        {
            var phase = isEscape ? HuntPhase.EscapeConfirm : HuntPhase.BetweenWaves;
            if (_decisionTitlePhase == phase &&
                string.Equals(_decisionTitleLanguage, LocalizationService.Language))
            {
                return;
            }

            if (_decisionTitle == null)
            {
                // Подпись могла остаться с ключом подтверждения побега: ищем оба ключа.
                _decisionTitle = FindLocalizedText(_decisionPanel, DecisionTitleKey) ??
                                 FindLocalizedText(_decisionPanel, EscapeTitleKey);
                if (_decisionTitle == null)
                {
                    return;
                }
            }

            _decisionTitlePhase = phase;
            _decisionTitleLanguage = LocalizationService.Language;
            _decisionTitle.SetKey(isEscape ? EscapeTitleKey : DecisionTitleKey);
        }

        /// <summary>Ищет подпись с указанным ключом перевода среди детей объекта.</summary>
        private static LocalizedText FindLocalizedText(GameObject root, string key)
        {
            if (root == null)
            {
                return null;
            }

            var labels = root.GetComponentsInChildren<LocalizedText>(true);
            for (var index = 0; index < labels.Length; index++)
            {
                if (labels[index] != null && labels[index].Key == key)
                {
                    return labels[index];
                }
            }

            return null;
        }

        /// <summary>
        /// Строка «Отладочный старт: волна N из M · улучшений: K».
        /// Первая волна означает обычный старт с выбором улучшения.
        /// </summary>
        private void UpdateDebugWaveLabel(HuntState hunt)
        {
            if (!IsDebugWaveAvailable() ||
                _startView == null ||
                _startView.DebugWaveLabel == null ||
                _huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var hasDebugWave = EntityManager.HasComponent<DebugStartWave>(huntEntity);
            var wave = hasDebugWave
                ? EntityManager.GetComponentData<DebugStartWave>(huntEntity).Wave
                : HuntDefaults.FirstWaveNumber;
            wave = Mathf.Clamp(wave, HuntDefaults.FirstWaveNumber, hunt.TotalWaves);

            var value = LocalizationService.Format(DebugWaveLabelKey, wave, hunt.TotalWaves, wave - HuntDefaults.FirstWaveNumber);
            if (_startView.DebugWaveLabel.text != value)
            {
                _startView.DebugWaveLabel.text = value;
            }

            // Состояние пишется один раз: по этой строке отладочный старт проверяется в development-сборке.
            if (!_debugWaveLogged)
            {
                _debugWaveLogged = true;
                Debug.Log(string.Format(
                    DebugWaveAvailableFormat,
                    wave,
                    hunt.TotalWaves,
                    wave - HuntDefaults.FirstWaveNumber,
                    hasDebugWave));
            }
        }

        /// <summary>Клик по кнопкам «−» и «+» меняет волну отладочного старта.</summary>
        private void HandleDebugWaveInput(bool showStart)
        {
            if (!showStart ||
                !IsDebugWaveAvailable() ||
                _startView == null ||
                _startView.DebugWaveMinus == null ||
                _startView.DebugWavePlus == null)
            {
                return;
            }

            var overMinus = IsPointerOver(_startView.DebugWaveMinus);
            var overPlus = IsPointerOver(_startView.DebugWavePlus);
            UpdateButtonTint(_startView.DebugWaveMinus, true, overMinus);
            UpdateButtonTint(_startView.DebugWavePlus, true, overPlus);

            if (UnityEngine.Time.unscaledTime - _startShownAt < ConfirmGuardSeconds)
            {
                return;
            }

            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (overMinus)
            {
                ChangeDebugWave(-1);
            }
            else if (overPlus)
            {
                ChangeDebugWave(1);
            }
        }

        /// <summary>Отладочная строка и компонент DebugStartWave есть только в редакторе и development-сборке.</summary>
        private static bool IsDebugWaveAvailable()
        {
            return Application.isEditor || Debug.isDebugBuild;
        }

        /// <summary>Записывает выбранную волну в компонент отладочного старта.</summary>
        private void ChangeDebugWave(int delta)
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var hunt = EntityManager.GetComponentData<HuntState>(huntEntity);
            var current = EntityManager.HasComponent<DebugStartWave>(huntEntity)
                ? EntityManager.GetComponentData<DebugStartWave>(huntEntity).Wave
                : HuntDefaults.FirstWaveNumber;

            current = Mathf.Clamp(current, HuntDefaults.FirstWaveNumber, hunt.TotalWaves);
            var next = Mathf.Clamp(current + delta, HuntDefaults.FirstWaveNumber, hunt.TotalWaves);

            if (EntityManager.HasComponent<DebugStartWave>(huntEntity))
            {
                EntityManager.SetComponentData(huntEntity, new DebugStartWave { Wave = next });
            }
            else
            {
                EntityManager.AddComponentData(huntEntity, new DebugStartWave { Wave = next });
            }

            UpdateDebugWaveLabel(hunt);
            Debug.Log(string.Format(DebugWaveMessageFormat, next));
        }

        /// <summary>Ставит в HuntState запрос на продолжение охоты. Применяет его HuntStateSystem.</summary>
        private void RequestContinue()
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            if (state.Phase != HuntPhase.BetweenWaves && state.Phase != HuntPhase.EscapeConfirm)
            {
                return;
            }

            if (state.ContinueRequested)
            {
                return;
            }

            state.ContinueRequested = true;
            EntityManager.SetComponentData(huntEntity, state);
            Debug.Log(DecisionStayMessage);
        }

        /// <summary>Ставит в HuntState запрос на выход из охоты с экрана решения.</summary>
        private void RequestExit()
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            if (state.Phase != HuntPhase.BetweenWaves && state.Phase != HuntPhase.EscapeConfirm)
            {
                return;
            }

            if (state.ExitRequested)
            {
                return;
            }

            state.ExitRequested = true;
            EntityManager.SetComponentData(huntEntity, state);
            Debug.Log(DecisionExitMessage);
        }

        /// <summary>Ставит в HuntState запрос на выбор улучшения. Применяет его HuntStateSystem.</summary>
        private void RequestUpgrade(int index)
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            if (index < 0 || index >= UpgradeRuleDefaults.ChoiceCount)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            if (state.Phase != HuntPhase.UpgradeSelection || state.UpgradeChoiceRequested)
            {
                return;
            }

            var title = string.Empty;
            if (EntityManager.HasBuffer<UpgradeChoices>(huntEntity))
            {
                var choices = EntityManager.GetBuffer<UpgradeChoices>(huntEntity, true);
                if (index < choices.Length)
                {
                    title = LocalizationService.Get(UpgradeCatalog.Get(choices[index].Id).TitleKey);
                }
            }

            state.UpgradeChoiceRequested = true;
            state.SelectedUpgradeIndex = index;
            EntityManager.SetComponentData(huntEntity, state);

            Debug.Log(title.Length > 0
                ? string.Format(UpgradeSelectMessageFormat, title)
                : string.Format(UpgradeSelectFallbackFormat, index + 1));
        }

        /// <summary>Обновляет строку «Волна N/M  Ресурсы: K» в правом верхнем углу.</summary>
        private void UpdateStatus(HuntState hunt)
        {
            if (_statusText == null)
            {
                return;
            }

            var visible = hunt.Phase is HuntPhase.UpgradeSelection or HuntPhase.BetweenWaves
                or HuntPhase.EscapeConfirm or HuntPhase.WaveActive or HuntPhase.WaveCleared;
            if (_statusText.enabled != visible)
            {
                _statusText.enabled = visible;
            }

            if (!visible)
            {
                return;
            }

            var wave = hunt.Phase is HuntPhase.UpgradeSelection or HuntPhase.BetweenWaves
                ? hunt.PendingWaveNumber
                : hunt.WaveNumber;
            var wallet = SystemAPI.TryGetSingleton<ResourceWallet>(out var collected) ? collected : default;
            var value = LocalizationService.Format(
                StatusKey,
                wave,
                hunt.TotalWaves,
                wallet.Value,
                wallet.RelicValue);

            if (_statusText.text != value)
            {
                _statusText.text = value;
            }
        }

        /// <summary>Один раз печатает, какой модуль ввода UI активен: помогает при отладке кликов.</summary>
        private void LogDiagnosticsOnce()
        {
            if (_diagnosticsLogged)
            {
                return;
            }

            _diagnosticsLogged = true;

            var eventSystem = EventSystem.current;
            var module = eventSystem != null ? eventSystem.currentInputModule : null;
            var moduleName = module != null ? module.GetType().Name : "нет";

            Debug.Log(string.Format(
                UiDiagnosticsFormat,
                eventSystem != null ? "есть" : "нет",
                moduleName,
                Mouse.current != null ? "есть" : "нет",
                Keyboard.current != null ? "есть" : "нет"));

            LogCanvasDiagnostics();
        }

        /// <summary>Печатает состояние канваса и GraphicRaycaster: проверка, что рейкаст вообще возможен.</summary>
        private void LogCanvasDiagnostics()
        {
            var canvas = _canvasObject.GetComponent<Canvas>();
            var rect = _canvasObject.GetComponent<RectTransform>();
            var raycaster = _canvasObject.GetComponent<GraphicRaycaster>();

            var size = rect != null ? rect.rect.size : Vector2.zero;
            var raycastState = raycaster != null && raycaster.enabled ? RaycasterOn : RaycasterOff;

            Debug.Log(string.Format(
                CanvasDiagnosticsFormat,
                canvas != null ? canvas.renderMode.ToString() : "нет",
                canvas != null ? canvas.sortingOrder : 0,
                size.x.ToString("0"),
                size.y.ToString("0"),
                raycastState));
        }

        /// <summary>
        /// Ручной рейкаст в точку клика: показывает, видит ли uGUI наш канвас и попадает ли курсор в кнопку.
        /// </summary>
        private void LogPointerDiagnostics()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                Debug.Log(NoEventSystemMessage);
                return;
            }

            var position = Mouse.current.position.ReadValue();
            var data = new PointerEventData(eventSystem) { position = position };
            var results = new List<RaycastResult>();
            eventSystem.RaycastAll(data, results);

            var top = results.Count > 0 ? results[0].gameObject.name : NoHitName;
            var buttonRect = GetVisibleButtonRect();
            var insideButton = buttonRect != null &&
                               RectTransformUtility.RectangleContainsScreenPoint(buttonRect, position, null);

            Debug.Log(string.Format(
                PointerDiagnosticsFormat,
                results.Count,
                top,
                insideButton ? "да" : "нет",
                position.x,
                position.y));
        }

        /// <summary>Возвращает RectTransform кнопки активного экрана.</summary>
        private RectTransform GetVisibleButtonRect()
        {
            if (_startPanel != null && _startPanel.activeSelf && _startView != null && _startView.StartButton != null)
            {
                return _startView.StartButton.Rect;
            }

            if (_resultPanel != null && _resultPanel.activeSelf && _resultView != null && _resultView.TribeButton != null)
            {
                return _resultView.TribeButton.Rect;
            }

            return null;
        }

        private void SetPanelsVisible(bool showStart, bool showResult, bool showUpgrade, bool showDecision)
        {
            if (_startPanel != null && _startPanel.activeSelf != showStart)
            {
                _startPanel.SetActive(showStart);
                if (showStart)
                {
                    _startShownAt = UnityEngine.Time.unscaledTime;
                }
            }

            if (_resultPanel != null && _resultPanel.activeSelf != showResult)
            {
                _resultPanel.SetActive(showResult);
                if (showResult)
                {
                    _resultShownAt = UnityEngine.Time.unscaledTime;
                }
            }

            if (_upgradePanel != null && _upgradePanel.activeSelf != showUpgrade)
            {
                _upgradePanel.SetActive(showUpgrade);
                if (showUpgrade)
                {
                    _upgradeShownAt = UnityEngine.Time.unscaledTime;
                    _upgradePopulated = false;
                    _populatedScreenWave = int.MinValue;
                }
            }

            if (_decisionPanel != null && _decisionPanel.activeSelf != showDecision)
            {
                _decisionPanel.SetActive(showDecision);
                if (showDecision)
                {
                    _decisionShownAt = UnityEngine.Time.unscaledTime;
                }
            }
        }

        private void UpdateResult(HuntState hunt)
        {
            if (_resultView == null)
            {
                return;
            }

            var expelled = hunt.Phase == HuntPhase.Expelled;
            UpdateResultTitle(hunt, expelled);
            UpdateResultSubtitle(hunt, expelled);
            UpdateResultResources(hunt, expelled);
            UpdateResultButtonLabel(expelled);
        }

        /// <summary>Заголовок итога зависит от фазы и языка; верхний регистр не пересчитываем каждый кадр.</summary>
        private void UpdateResultTitle(HuntState hunt, bool expelled)
        {
            if (_resultView.Title == null)
            {
                return;
            }

            if (_resultTitlePhase == hunt.Phase &&
                string.Equals(_resultTitleLanguage, LocalizationService.Language))
            {
                return;
            }

            _resultTitlePhase = hunt.Phase;
            _resultTitleLanguage = LocalizationService.Language;

            // Заголовок итога набран прописными в обоих языках.
            var titleKey = hunt.Phase switch
            {
                HuntPhase.Victory => VictoryTitleKey,
                HuntPhase.Defeat => DefeatTitleKey,
                HuntPhase.Expelled => ExpelledTitleKey,
                _ => ExitTitleKey
            };
            _resultView.Title.text = LocalizationService.Get(titleKey).ToUpperInvariant();
        }

        /// <summary>
        /// Волны, добыча и последствия: изгнание, новый или уже сработавший «Позор племени».
        /// </summary>
        private void UpdateResultSubtitle(HuntState hunt, bool expelled)
        {
            if (_resultView.Subtitle == null)
            {
                return;
            }

            // При поражении и побеге из боя текущая волна не пройдена.
            var fled = hunt.FledDuringWave || expelled;
            var completedWaves = hunt.Phase == HuntPhase.Defeat || fled
                ? hunt.WaveNumber - 1
                : hunt.WaveNumber;
            completedWaves = Mathf.Clamp(completedWaves, 0, hunt.TotalWaves);

            var waves = LocalizationService.Format(ResultWavesKey, completedWaves, hunt.TotalWaves);
            string value;
            if (expelled)
            {
                value = LocalizationService.Get(ExpelledHintKey) + "\n" + waves;
            }
            else if (hunt.FledDuringWave)
            {
                value = waves + "\n" + LocalizationService.Get(ShameNextKey);
            }
            else if (hunt.ShameApplied)
            {
                value = waves + "\n" + LocalizationService.Get(ShameAppliedKey);
            }
            else
            {
                value = waves;
            }

            if (_resultView.Subtitle.text != value)
            {
                _resultView.Subtitle.text = value;
            }
        }

        /// <summary>После изгнания ресурсы не начисляются, поэтому строка добычи пустая.</summary>
        private void UpdateResultResources(HuntState hunt, bool expelled)
        {
            if (_resultView.Resources == null)
            {
                return;
            }

            var value = string.Empty;
            if (!expelled)
            {
                var resources = SystemAPI.TryGetSingleton<ResourceWallet>(out var wallet) ? wallet : default;
                value = LocalizationService.Format(ResultResourcesKey, resources.Value, resources.RelicValue);
            }

            if (_resultView.Resources.text != value)
            {
                _resultView.Resources.text = value;
            }
        }

        /// <summary>После изгнания кнопка ведёт в главное меню, в остальных случаях — в Племя.</summary>
        private void UpdateResultButtonLabel(bool expelled)
        {
            var key = expelled ? ResultMenuKey : ResultTribeKey;
            if (_resultButtonKey == key && _resultButtonLabel != null)
            {
                return;
            }

            if (_resultButtonLabel == null && _resultView.TribeButton != null)
            {
                _resultButtonLabel = FindLocalizedText(_resultView.TribeButton.gameObject, ResultTribeKey) ??
                                     _resultView.TribeButton.GetComponentInChildren<LocalizedText>(true);
                if (_resultButtonLabel == null)
                {
                    return;
                }
            }

            if (_resultButtonLabel == null)
            {
                return;
            }

            _resultButtonKey = key;
            _resultButtonLabel.SetKey(key);
        }

        /// <summary>Обработчик кнопки стартового экрана.</summary>
        private void OnStartButtonClicked()
        {
            RequestStart(isButton: true);
        }

        /// <summary>Обработчик кнопки «В племя» на итоговом экране.</summary>
        private void OnTribeButtonClicked()
        {
            RequestTribe();
        }

        /// <summary>
        /// Ставит запрос перехода в Племя. Сцену загружает HuntSceneFlow,
        /// потому что ECS-система не должна менять сцену напрямую.
        /// </summary>
        private void RequestTribe()
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            // Изгнанного охотника племя не принимает: возвращаемся в главное меню.
            if (state.Phase == HuntPhase.Expelled)
            {
                if (state.MenuRequested)
                {
                    return;
                }

                state.MenuRequested = true;
                EntityManager.SetComponentData(huntEntity, state);
                Debug.Log(MenuButtonMessage);
                return;
            }

            if (state.TribeRequested)
            {
                return;
            }

            state.TribeRequested = true;
            EntityManager.SetComponentData(huntEntity, state);
            Debug.Log(TribeButtonMessage);
        }

        private void RequestStart(bool isButton)
        {
            SetRequest(isButton);
        }

        /// <summary>Ставит request-флаг старта в HuntState, не меняя остальные поля.</summary>
        private void SetRequest(bool isButton)
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            // Кнопка и прямой опрос ввода могут сработать в одном кадре: запрос ставим один раз.
            if (state.StartRequested)
            {
                return;
            }

            state.StartRequested = true;
            EntityManager.SetComponentData(huntEntity, state);

            Debug.Log(isButton ? StartButtonMessage : StartInputMessage);
        }

        /// <summary>
        /// Уничтожает созданный UI и сбрасывает ссылки.
        /// Нужен при выходе в главное меню: ECS-мир остаётся, а канвас сцены Gameplay исчезает.
        /// </summary>
        private void DestroyUi()
        {
            if (_canvasObject != null)
            {
                Object.Destroy(_canvasObject);
            }

            if (_eventSystemObject != null)
            {
                Object.Destroy(_eventSystemObject);
            }

            _canvasObject = null;
            _eventSystemObject = null;
            _startPanel = null;
            _resultPanel = null;
            _upgradePanel = null;
            _decisionPanel = null;
            _startView = null;
            _resultView = null;
            _upgradeView = null;
            _decisionView = null;
            _statusText = null;
        }

        private void BuildUi()
        {
            if (_registry == null)
            {
                Debug.LogError(MissingRegistryMessage);
                _uiUnavailable = true;
                return;
            }

            // Новая сцена — новая диагностика: прошлые флаги относятся к уничтоженному UI.
            _diagnosticsLogged = false;
            _debugWaveLogged = false;
            _upgradePopulated = false;
            _populatedScreenWave = int.MinValue;

            _canvasObject = new GameObject(CanvasObjectName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ScreenSortingOrder;

            var scaler = _canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            EnsureEventSystem();

            _startPanel = InstantiateScreen(_registry.StartScreen, StartScreenLabel);
            _resultPanel = InstantiateScreen(_registry.ResultScreen, ResultScreenLabel);
            _upgradePanel = InstantiateScreen(_registry.UpgradeScreen, UpgradeScreenLabel);
            _decisionPanel = InstantiateScreen(_registry.DecisionScreen, DecisionScreenLabel);
            _statusText = InstantiateStatus(_registry.Status);

            _startView = BindView<HuntStartScreenView>(_startPanel);
            _resultView = BindView<HuntResultScreenView>(_resultPanel);
            _upgradeView = BindView<HuntUpgradeScreenView>(_upgradePanel);
            _decisionView = BindView<HuntDecisionScreenView>(_decisionPanel);

            BindButtons();

            if (_startPanel != null)
            {
                _startPanel.SetActive(true);
            }

            if (_resultPanel != null)
            {
                _resultPanel.SetActive(false);
            }

            if (_upgradePanel != null)
            {
                _upgradePanel.SetActive(false);
            }

            if (_decisionPanel != null)
            {
                _decisionPanel.SetActive(false);
            }

            // Отладочная строка лежит в prefab-е, но в релизной сборке не нужна.
            if (_startView != null && _startView.DebugWaveRow != null)
            {
                _startView.DebugWaveRow.SetActive(IsDebugWaveAvailable());
            }

            _startShownAt = UnityEngine.Time.unscaledTime;
        }

        /// <summary>Создаёт экран из prefab-а и возвращает его корневой объект.</summary>
        private GameObject InstantiateScreen(GameObject prefab, string label)
        {
            if (prefab == null)
            {
                Debug.LogError(string.Format(MissingScreenPrefabFormat, label));
                return null;
            }

            return Object.Instantiate(prefab, _canvasObject.transform, false);
        }

        /// <summary>Создаёт статусную строку и возвращает её текст.</summary>
        private Text InstantiateStatus(GameObject prefab)
        {
            if (prefab == null)
            {
                Debug.LogError(string.Format(MissingScreenPrefabFormat, StatusScreenLabel));
                return null;
            }

            var instance = Object.Instantiate(prefab, _canvasObject.transform, false);
            var view = instance.GetComponent<HuntStatusView>();
            if (view == null)
            {
                Debug.LogError(string.Format(MissingViewComponentFormat, instance.name, nameof(HuntStatusView)));
                return null;
            }

            return view.Text;
        }

        /// <summary>Берёт компонент представления с корня экрана.</summary>
        private static T BindView<T>(GameObject panel) where T : Component
        {
            if (panel == null)
            {
                return null;
            }

            var view = panel.GetComponent<T>();
            if (view == null)
            {
                Debug.LogError(string.Format(MissingViewComponentFormat, panel.name, typeof(T).Name));
            }

            return view;
        }

        /// <summary>Подписывает кнопки prefab-ов на обработчики экранов.</summary>
        private void BindButtons()
        {
            var startButton = _startView != null ? _startView.StartButton : null;
            if (startButton != null && startButton.Button != null)
            {
                startButton.Button.onClick.AddListener(OnStartButtonClicked);
            }

            var tribeButton = _resultView != null ? _resultView.TribeButton : null;
            if (tribeButton != null && tribeButton.Button != null)
            {
                tribeButton.Button.onClick.AddListener(OnTribeButtonClicked);
            }
        }

        /// <summary>
        /// Кнопкам нужен EventSystem с модулем нового Input System.
        /// Существующий EventSystem переиспользуется: если у него нет модуля, он добавляется.
        /// </summary>
        private void EnsureEventSystem()
        {
            var eventSystem = Object.FindAnyObjectByType<EventSystem>();

            if (eventSystem == null)
            {
                _eventSystemObject = new GameObject(EventSystemObjectName, typeof(EventSystem));
                eventSystem = _eventSystemObject.GetComponent<EventSystem>();
            }

            if (eventSystem.GetComponent<BaseInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }
    }
}
