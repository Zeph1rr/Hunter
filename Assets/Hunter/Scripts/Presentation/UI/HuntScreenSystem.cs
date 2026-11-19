using Hunter.Core;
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
    /// Стартовый экран и экран итога охоты.
    /// Строит uGUI программно, чтобы сцена не зависела от ручной сборки панелей.
    /// Только читает ECS и отправляет request-флаги в HuntState.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class HuntScreenSystem : SystemBase
    {
        private const string FontResourceName = "LegacyRuntime.ttf";
        private const string FallbackFontResourceName = "Arial.ttf";
        private const string CanvasObjectName = "HuntScreens";
        private const string EventSystemObjectName = "EventSystem";
        private const string StartPanelName = "StartPanel";
        private const string ResultPanelName = "ResultPanel";
        private const string PrimaryButtonObjectName = "Button";
        private const string SecondaryButtonObjectName = "SecondaryButton";

        private const string StartTitle = "ОХОТА";
        private const string StartHint = "Отбей 5 волн и выживи";
        private const string StartButtonLabel = "Начать охоту";
        private const string VictoryTitle = "ПОБЕДА";
        private const string DefeatTitle = "ПОРАЖЕНИЕ";
        private const string ExitTitle = "ОХОТА ЗАВЕРШЕНА";
        private const string RestartButtonLabel = "Заново";
        private const string MenuButtonLabel = "Выйти в меню";
        private const string MainMenuMessage = "[HuntUI] кнопка: выйти в меню";
        private const string ResultResourcesFormat = "Собрано ресурсов: {0}";
        private const string ResultWavesFormat = "Пройдено волн: {0} из {1}";
        private const string MissingFontMessage = "HuntScreenSystem: не найден встроенный шрифт UI, тексты не отобразятся.";
        private const string UiDiagnosticsFormat =
            "[HuntUI] EventSystem={0}, модуль={1}, клик мышью={2}, клавиатура={3}";
        private const string StartButtonMessage = "[HuntUI] кнопка: старт";
        private const string StartInputMessage = "[HuntUI] ввод: старт";
        private const string RestartButtonMessage = "[HuntUI] кнопка: перезапуск";
        private const string RestartInputMessage = "[HuntUI] ввод: перезапуск";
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
        private const string UpgradePanelName = "UpgradePanel";
        private const string UpgradeHintObjectName = "UpgradeHint";
        private const string UpgradeTitleObjectName = "UpgradeTitle";
        private const string UpgradeTitle = "ВЫБЕРИТЕ УЛУЧШЕНИЕ";
        private const string UpgradeHintFormat = "Волна {0} из {1} · клик по карточке или клавиши 1–3";
        private const string UpgradeDebugHintFormat = "Улучшение {0} из {1} · клик по карточке или клавиши 1–3";
        private const string UpgradeCardNamePrefix = "UpgradeCard";
        private const string UpgradeCardTitleObjectName = "Title";
        private const string UpgradeCardDescriptionObjectName = "Description";
        private const string UpgradeCardHotkeyObjectName = "Hotkey";
        private const string StatusObjectName = "Status";
        private const string StatusFormat = "Волна {0}/{1}    Ресурсы: {2}";

        private const string DecisionPanelName = "DecisionPanel";
        private const string DecisionTitleObjectName = "DecisionTitle";
        private const string DecisionHintObjectName = "DecisionHint";
        private const string DecisionTitle = "ПРОДОЛЖИТЬ ОХОТУ?";
        private const string DecisionHintFormat = "Волна {0} из {1} пройдена";
        private const string StayButtonLabel = "Остаться";
        private const string ExitButtonLabel = "Выйти из охоты";
        private const string StayButtonName = "StayButton";
        private const string ExitButtonName = "ExitButton";
        private const string DecisionStayMessage = "[HuntUI] решение: остаться";
        private const string DecisionExitMessage = "[HuntUI] решение: выйти";

        // Отладочный старт с выбранной волны: есть только в редакторе и development-сборках.
        private const string DebugWaveRowName = "DebugWaveRow";
        private const string DebugWaveLabelObjectName = "DebugWaveLabel";
        private const string DebugWaveMinusObjectName = "DebugWaveMinus";
        private const string DebugWavePlusObjectName = "DebugWavePlus";
        private const string DebugWaveMinusLabel = "−";
        private const string DebugWavePlusLabel = "+";
        private const string DebugWaveLabelFormat = "Отладочный старт: волна {0} из {1} · улучшений: {2}";
        private const string DebugWaveMessageFormat = "[HuntUI] отладочный старт: волна {0}";
        private const string DebugWaveAvailableFormat =
            "[HuntUI] отладочный старт: волна {0} из {1}, улучшений {2}, компонент={3}";
        private const float DebugWaveFontSize = 26f;
        private const float DebugWaveButtonFontSize = 30f;

        private const int ScreenSortingOrder = 10;
        private const float OverlayAlpha = 0.78f;
        private const float TitleFontSize = 72f;
        private const float SubtitleFontSize = 32f;
        private const float ResourcesFontSize = 36f;
        private const float ButtonFontSize = 34f;
        private const float UpgradeTitleFontSize = 48f;
        private const float UpgradeHintFontSize = 26f;
        private const float UpgradeCardTitleFontSize = 34f;
        private const float UpgradeCardDescriptionFontSize = 26f;
        private const float UpgradeCardHotkeyFontSize = 30f;
        private const float StatusFontSize = 30f;
        private const float DecisionTitleFontSize = 56f;
        private const float DecisionHintFontSize = 30f;
        private const float DecisionButtonFontSize = 32f;
        private const float MatchWidthOrHeight = 0.5f;

        private const float UpgradeCardWidth = 420f;
        private const float UpgradeCardHeight = 380f;
        private const float UpgradeCardGap = 40f;
        private const float UpgradeCardOffsetY = -20f;
        private const float StatusMargin = 24f;
        private const float StatusWidth = 480f;
        private const float StatusHeight = 40f;

        /// <summary>Задержка после показа экрана, чтобы клик по фокусу окна не запускал охоту.</summary>
        private const float ConfirmGuardSeconds = 0.3f;

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        private static readonly Vector2 SingleButtonMin = new Vector2(0.35f, 0.18f);
        private static readonly Vector2 SingleButtonMax = new Vector2(0.65f, 0.3f);
        private static readonly Vector2 TwoButtonLeftMin = new Vector2(0.18f, 0.18f);
        private static readonly Vector2 TwoButtonLeftMax = new Vector2(0.46f, 0.3f);
        private static readonly Vector2 TwoButtonRightMin = new Vector2(0.54f, 0.18f);
        private static readonly Vector2 TwoButtonRightMax = new Vector2(0.82f, 0.3f);
        private static readonly Color OverlayColor = new Color(0.05f, 0.07f, 0.1f, OverlayAlpha);
        private static readonly Color ButtonColor = new Color(0.36f, 0.56f, 0.95f, 1f);
        private static readonly Color ButtonHoverColor = new Color(0.47f, 0.66f, 1f, 1f);
        private static readonly Color StayButtonColor = new Color(0.3f, 0.6f, 0.36f, 1f);
        private static readonly Color StayButtonHoverColor = new Color(0.4f, 0.75f, 0.46f, 1f);
        private static readonly Color ExitButtonColor = new Color(0.62f, 0.28f, 0.26f, 1f);
        private static readonly Color ExitButtonHoverColor = new Color(0.78f, 0.36f, 0.33f, 1f);
        private static readonly Color UpgradeCardColor = new Color(0.13f, 0.18f, 0.28f, 0.98f);
        private static readonly Color UpgradeCardHoverColor = new Color(0.2f, 0.28f, 0.42f, 1f);
        private static readonly Color DebugWaveButtonColor = new Color(0.22f, 0.28f, 0.38f, 1f);
        private static readonly Color DebugWaveButtonHoverColor = new Color(0.32f, 0.4f, 0.52f, 1f);

        private GameObject _canvasObject;
        private GameObject _eventSystemObject;
        private GameObject _startPanel;
        private GameObject _resultPanel;
        private GameObject _upgradePanel;
        private GameObject _decisionPanel;
        private Text _resultTitle;
        private Text _resultSubtitle;
        private Text _resultResources;
        private Text _upgradeHint;
        private Text _statusText;
        private Text _decisionHint;
        private Image _startButtonImage;
        private Image _resultButtonImage;
        private Image _resultMenuButtonImage;
        private Image _stayButtonImage;
        private Image _exitButtonImage;
        private RectTransform _startButtonRect;
        private RectTransform _resultButtonRect;
        private RectTransform _resultMenuButtonRect;
        private RectTransform _stayButtonRect;
        private RectTransform _exitButtonRect;
        private Text _debugWaveText;
        private Image _debugWaveMinusImage;
        private Image _debugWavePlusImage;
        private RectTransform _debugWaveMinusRect;
        private RectTransform _debugWavePlusRect;
        private bool _debugWaveLogged;
        private readonly Image[] _upgradeCardImages = new Image[UpgradeRuleDefaults.ChoiceCount];
        private readonly RectTransform[] _upgradeCardRects = new RectTransform[UpgradeRuleDefaults.ChoiceCount];
        private readonly Text[] _upgradeCardTitles = new Text[UpgradeRuleDefaults.ChoiceCount];
        private readonly Text[] _upgradeCardDescriptions = new Text[UpgradeRuleDefaults.ChoiceCount];
        private EntityQuery _huntQuery;

        private float _startShownAt;
        private float _resultShownAt;
        private float _upgradeShownAt;
        private float _decisionShownAt;
        private bool _upgradePopulated;
        private int _populatedScreenWave = int.MinValue;
        private bool _diagnosticsLogged;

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

                return;
            }

            if (_canvasObject == null)
            {
                BuildUi();
            }

            LogDiagnosticsOnce();

            if (!SystemAPI.TryGetSingleton<HuntState>(out var hunt))
            {
                // Пока bootstrap не создал HuntState, показываем стартовый экран.
                SetPanelsVisible(true, false, false, false);
                return;
            }

            var showStart = hunt.Phase == HuntPhase.Preparing;
            var showResult = hunt.Phase is HuntPhase.Victory or HuntPhase.Defeat or HuntPhase.Exited;
            var showUpgrade = hunt.Phase == HuntPhase.UpgradeSelection;
            var showDecision = hunt.Phase == HuntPhase.BetweenWaves;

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
        /// На итоговом экране две кнопки: «Заново» и «Выйти в меню».
        /// </summary>
        private void HandleConfirmInput(bool showStart, bool showResult)
        {
            if (!showStart && !showResult)
            {
                return;
            }

            var overStart = showStart && IsPointerOver(_startButtonRect);
            var overRestart = showResult && IsPointerOver(_resultButtonRect);
            var overMenu = showResult && IsPointerOver(_resultMenuButtonRect);

            UpdateButtonTint(_startButtonImage, showStart, overStart, ButtonColor, ButtonHoverColor);
            UpdateButtonTint(_resultButtonImage, showResult, overRestart, ButtonColor, ButtonHoverColor);
            UpdateButtonTint(_resultMenuButtonImage, showResult, overMenu, ButtonColor, ButtonHoverColor);

            var shownAt = showResult ? _resultShownAt : _startShownAt;
            if (UnityEngine.Time.unscaledTime - shownAt < ConfirmGuardSeconds)
            {
                return;
            }

            var clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

            if (clicked && overMenu)
            {
                LogPointerDiagnostics();
                RequestMainMenu();
                return;
            }

            if (clicked && (overStart || overRestart))
            {
                LogPointerDiagnostics();
                if (showStart)
                {
                    RequestStart(isButton: true);
                }
                else
                {
                    RequestRestart(isButton: true);
                }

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
                RequestRestart(isButton: false);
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

        /// <summary>Space и Enter подтверждают экран без мыши.</summary>
        private static bool IsKeyboardConfirmPressed()
        {
            var keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
        }

        /// <summary>Подсветка кнопки без uGUI-событий: цвет меняется по положению курсора.</summary>
        private static void UpdateButtonTint(
            Image image,
            bool visible,
            bool hovered,
            Color normalColor,
            Color hoveredColor)
        {
            if (image == null)
            {
                return;
            }

            var color = visible && hovered ? hoveredColor : normalColor;
            if (image.color != color)
            {
                image.color = color;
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

            var hovered = -1;
            for (var index = 0; index < _upgradeCardRects.Length; index++)
            {
                if (IsPointerOver(_upgradeCardRects[index]))
                {
                    hovered = index;
                    break;
                }
            }

            for (var index = 0; index < _upgradeCardImages.Length; index++)
            {
                UpdateCardTint(_upgradeCardImages[index], index == hovered);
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

            var overStay = IsPointerOver(_stayButtonRect);
            var overExit = IsPointerOver(_exitButtonRect);

            UpdateButtonTint(_stayButtonImage, true, overStay, StayButtonColor, StayButtonHoverColor);
            UpdateButtonTint(_exitButtonImage, true, overExit, ExitButtonColor, ExitButtonHoverColor);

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
        private static void UpdateCardTint(Image image, bool hovered)
        {
            if (image == null)
            {
                return;
            }

            var color = hovered ? UpgradeCardHoverColor : UpgradeCardColor;
            if (image.color != color)
            {
                image.color = color;
            }
        }

        /// <summary>Показывает выбранные варианты и номер будущей волны.</summary>
        private void UpdateUpgradePanel(HuntState hunt)
        {
            if (_upgradeHint != null)
            {
                // При отладочном старте экранов несколько: показываем прогресс выбора
                // и общее число улучшений за пропущенные волны.
                _upgradeHint.text = hunt.UpgradeScreensLeft > 0
                    ? string.Format(
                        UpgradeDebugHintFormat,
                        hunt.UpgradeScreenWave,
                        hunt.UpgradeScreenWave + hunt.UpgradeScreensLeft - 1)
                    : string.Format(UpgradeHintFormat, hunt.PendingWaveNumber, hunt.TotalWaves);
            }

            if (_upgradePopulated && _populatedScreenWave == hunt.UpgradeScreenWave)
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

            for (var index = 0; index < _upgradeCardTitles.Length; index++)
            {
                if (index < choices.Length)
                {
                    var definition = UpgradeCatalog.Get(choices[index].Id);
                    _upgradeCardTitles[index].text = definition.Title;
                    _upgradeCardDescriptions[index].text = definition.Description;
                }
                else
                {
                    _upgradeCardTitles[index].text = string.Empty;
                    _upgradeCardDescriptions[index].text = string.Empty;
                }
            }

            _upgradePopulated = true;
            _populatedScreenWave = hunt.UpgradeScreenWave;
        }

        /// <summary>Показывает, какая волна пройдена.</summary>
        private void UpdateDecisionPanel(HuntState hunt)
        {
            if (_decisionHint == null)
            {
                return;
            }

            var value = string.Format(DecisionHintFormat, hunt.WaveNumber, hunt.TotalWaves);
            if (_decisionHint.text != value)
            {
                _decisionHint.text = value;
            }
        }

        /// <summary>
        /// Собирает отладочную строку стартового экрана: номер волны и две кнопки.
        /// Вызывается только в редакторе и development-сборках.
        /// </summary>
        private void BuildDebugWaveRow(Font font, RectTransform panel)
        {
            var rowRect = CreateRect(DebugWaveRowName, panel);
            rowRect.anchorMin = new Vector2(0.22f, 0.03f);
            rowRect.anchorMax = new Vector2(0.78f, 0.12f);
            rowRect.offsetMin = Vector2.zero;
            rowRect.offsetMax = Vector2.zero;

            _debugWaveText = CreateText(
                DebugWaveLabelObjectName,
                rowRect,
                font,
                string.Empty,
                DebugWaveFontSize,
                new Vector2(0.18f, 0f),
                new Vector2(0.82f, 1f));

            _debugWaveMinusImage = CreateDebugWaveButton(
                font,
                rowRect,
                DebugWaveMinusObjectName,
                DebugWaveMinusLabel,
                new Vector2(0f, 0f),
                new Vector2(0.15f, 1f),
                out _debugWaveMinusRect);

            _debugWavePlusImage = CreateDebugWaveButton(
                font,
                rowRect,
                DebugWavePlusObjectName,
                DebugWavePlusLabel,
                new Vector2(0.85f, 0f),
                new Vector2(1f, 1f),
                out _debugWavePlusRect);
        }

        /// <summary>Кнопка отладочного переключателя волны.</summary>
        private static Image CreateDebugWaveButton(
            Font font,
            RectTransform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out RectTransform rect)
        {
            rect = CreateRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = rect.gameObject.AddComponent<Image>();
            image.color = DebugWaveButtonColor;

            CreateText("Label", rect, font, label, DebugWaveButtonFontSize, Vector2.zero, Vector2.one);
            return image;
        }

        /// <summary>
        /// Строка «Отладочный старт: волна N из M · улучшений: K».
        /// Первая волна означает обычный старт с выбором улучшения.
        /// </summary>
        private void UpdateDebugWaveLabel(HuntState hunt)
        {
            if (_debugWaveText == null || _huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var hasDebugWave = EntityManager.HasComponent<DebugStartWave>(huntEntity);
            var wave = hasDebugWave
                ? EntityManager.GetComponentData<DebugStartWave>(huntEntity).Wave
                : HuntDefaults.FirstWaveNumber;
            wave = Mathf.Clamp(wave, HuntDefaults.FirstWaveNumber, hunt.TotalWaves);

            var value = string.Format(DebugWaveLabelFormat, wave, hunt.TotalWaves, wave - HuntDefaults.FirstWaveNumber);
            if (_debugWaveText.text != value)
            {
                _debugWaveText.text = value;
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
            if (!showStart || _debugWaveMinusRect == null || _debugWavePlusRect == null)
            {
                return;
            }

            var overMinus = IsPointerOver(_debugWaveMinusRect);
            var overPlus = IsPointerOver(_debugWavePlusRect);
            UpdateButtonTint(_debugWaveMinusImage, true, overMinus, DebugWaveButtonColor, DebugWaveButtonHoverColor);
            UpdateButtonTint(_debugWavePlusImage, true, overPlus, DebugWaveButtonColor, DebugWaveButtonHoverColor);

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

            if (state.Phase != HuntPhase.BetweenWaves || state.ContinueRequested)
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

            if (state.Phase != HuntPhase.BetweenWaves || state.ExitRequested)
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
                    title = UpgradeCatalog.Get(choices[index].Id).Title;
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
                or HuntPhase.WaveActive or HuntPhase.WaveCleared;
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
            var resources = SystemAPI.TryGetSingleton<ResourceWallet>(out var wallet) ? wallet.Value : 0;
            var value = string.Format(StatusFormat, wave, hunt.TotalWaves, resources);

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
            var panel = _startPanel != null && _startPanel.activeSelf
                ? _startPanel
                : _resultPanel != null && _resultPanel.activeSelf ? _resultPanel : null;

            if (panel == null)
            {
                return null;
            }

            var button = panel.GetComponentInChildren<Button>();
            return button != null ? button.transform as RectTransform : null;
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
            if (_resultTitle != null)
            {
                _resultTitle.text = hunt.Phase switch
                {
                    HuntPhase.Victory => VictoryTitle,
                    HuntPhase.Defeat => DefeatTitle,
                    _ => ExitTitle
                };
            }

            if (_resultSubtitle != null)
            {
                // При поражении текущая волна не пройдена, в остальных фазах WaveNumber уже засчитан.
                var completedWaves = hunt.Phase == HuntPhase.Defeat ? hunt.WaveNumber - 1 : hunt.WaveNumber;
                completedWaves = Mathf.Clamp(completedWaves, 0, hunt.TotalWaves);
                _resultSubtitle.text = string.Format(ResultWavesFormat, completedWaves, hunt.TotalWaves);
            }

            if (_resultResources == null)
            {
                return;
            }

            var resources = SystemAPI.TryGetSingleton<ResourceWallet>(out var wallet) ? wallet.Value : 0;
            _resultResources.text = string.Format(ResultResourcesFormat, resources);
        }

        /// <summary>Обработчик кнопки стартового экрана.</summary>
        private void OnStartButtonClicked()
        {
            RequestStart(isButton: true);
        }

        /// <summary>Обработчик кнопки итогового экрана.</summary>
        private void OnRestartButtonClicked()
        {
            RequestRestart(isButton: true);
        }

        /// <summary>Обработчик кнопки «Выйти в меню» на итоговом экране.</summary>
        private void OnMenuButtonClicked()
        {
            RequestMainMenu();
        }

        /// <summary>
        /// Ставит запрос возврата в главное меню. Сцену загружает HuntSceneFlow,
        /// потому что ECS-система не должна менять сцену напрямую.
        /// </summary>
        private void RequestMainMenu()
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            if (state.MenuRequested)
            {
                return;
            }

            state.MenuRequested = true;
            EntityManager.SetComponentData(huntEntity, state);
            Debug.Log(MainMenuMessage);
        }

        private void RequestStart(bool isButton)
        {
            SetRequest(isStart: true, isButton: isButton);
        }

        private void RequestRestart(bool isButton)
        {
            SetRequest(isStart: false, isButton: isButton);
        }

        /// <summary>Ставит request-флаг в HuntState, не меняя остальные поля.</summary>
        private void SetRequest(bool isStart, bool isButton)
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            var state = EntityManager.GetComponentData<HuntState>(huntEntity);

            // Кнопка и прямой опрос ввода могут сработать в одном кадре: запрос ставим один раз.
            if (isStart ? state.StartRequested : state.RestartRequested)
            {
                return;
            }

            if (isStart)
            {
                state.StartRequested = true;
            }
            else
            {
                state.RestartRequested = true;
            }

            EntityManager.SetComponentData(huntEntity, state);

            Debug.Log(isStart
                ? (isButton ? StartButtonMessage : StartInputMessage)
                : (isButton ? RestartButtonMessage : RestartInputMessage));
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
            _resultTitle = null;
            _resultSubtitle = null;
            _resultResources = null;
            _upgradeHint = null;
            _statusText = null;
            _decisionHint = null;
            _startButtonImage = null;
            _resultButtonImage = null;
            _resultMenuButtonImage = null;
            _stayButtonImage = null;
            _exitButtonImage = null;
            _startButtonRect = null;
            _resultButtonRect = null;
            _resultMenuButtonRect = null;
            _stayButtonRect = null;
            _exitButtonRect = null;
            _debugWaveText = null;
            _debugWaveMinusImage = null;
            _debugWavePlusImage = null;
            _debugWaveMinusRect = null;
            _debugWavePlusRect = null;
        }

        private void BuildUi()
        {
            var font = LoadFont();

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

            _startPanel = CreatePanel(
                StartPanelName,
                font,
                StartTitle,
                StartHint,
                StartButtonLabel,
                string.Empty,
                out _,
                out _,
                out _,
                out _,
                out _);

            _startPanel.GetComponentInChildren<Button>().onClick.AddListener(OnStartButtonClicked);
            BindButton(_startPanel, PrimaryButtonObjectName, out _startButtonImage, out _startButtonRect);

            // Отладочный переключатель волны нужен только там, где есть development-инструменты.
            if (Application.isEditor || Debug.isDebugBuild)
            {
                BuildDebugWaveRow(font, (RectTransform)_startPanel.transform);
            }

            _resultPanel = CreatePanel(
                ResultPanelName,
                font,
                string.Empty,
                string.Empty,
                RestartButtonLabel,
                MenuButtonLabel,
                out _resultTitle,
                out _resultSubtitle,
                out _resultResources,
                out _,
                out _);

            BindButton(_resultPanel, PrimaryButtonObjectName, out _resultButtonImage, out _resultButtonRect);
            BindButton(_resultPanel, SecondaryButtonObjectName, out _resultMenuButtonImage, out _resultMenuButtonRect);
            _resultButtonRect.GetComponent<Button>().onClick.AddListener(OnRestartButtonClicked);
            _resultMenuButtonRect.GetComponent<Button>().onClick.AddListener(OnMenuButtonClicked);

            _upgradePanel = BuildUpgradePanel(font);
            _upgradePanel.SetActive(false);
            _decisionPanel = BuildDecisionPanel(font);
            _decisionPanel.SetActive(false);
            _statusText = CreateStatusText(font);

            _startPanel.SetActive(true);
            _resultPanel.SetActive(false);
            _startShownAt = UnityEngine.Time.unscaledTime;
        }

        /// <summary>Собирает панель выбора улучшения с тремя карточками.</summary>
        private GameObject BuildUpgradePanel(Font font)
        {
            var panelRect = CreateRect(UpgradePanelName, _canvasObject.transform);
            Stretch(panelRect);

            var background = panelRect.gameObject.AddComponent<Image>();
            background.color = OverlayColor;

            CreateText(
                UpgradeTitleObjectName,
                panelRect,
                font,
                UpgradeTitle,
                UpgradeTitleFontSize,
                new Vector2(0.1f, 0.8f),
                new Vector2(0.9f, 0.92f));

            _upgradeHint = CreateText(
                UpgradeHintObjectName,
                panelRect,
                font,
                string.Empty,
                UpgradeHintFontSize,
                new Vector2(0.1f, 0.72f),
                new Vector2(0.9f, 0.8f));

            for (var index = 0; index < UpgradeRuleDefaults.ChoiceCount; index++)
            {
                BuildUpgradeCard(font, panelRect, index);
            }

            return panelRect.gameObject;
        }

        /// <summary>Собирает экран решения между волнами: заголовок, подпись и две кнопки.</summary>
        private GameObject BuildDecisionPanel(Font font)
        {
            var panelRect = CreateRect(DecisionPanelName, _canvasObject.transform);
            Stretch(panelRect);

            var background = panelRect.gameObject.AddComponent<Image>();
            background.color = OverlayColor;

            CreateText(
                DecisionTitleObjectName,
                panelRect,
                font,
                DecisionTitle,
                DecisionTitleFontSize,
                new Vector2(0.1f, 0.62f),
                new Vector2(0.9f, 0.8f));

            _decisionHint = CreateText(
                DecisionHintObjectName,
                panelRect,
                font,
                string.Empty,
                DecisionHintFontSize,
                new Vector2(0.1f, 0.54f),
                new Vector2(0.9f, 0.62f));

            _stayButtonImage = CreateDecisionButton(
                font,
                panelRect,
                StayButtonName,
                StayButtonLabel,
                new Vector2(0.26f, 0.34f),
                new Vector2(0.47f, 0.46f),
                StayButtonColor,
                out _stayButtonRect);

            _exitButtonImage = CreateDecisionButton(
                font,
                panelRect,
                ExitButtonName,
                ExitButtonLabel,
                new Vector2(0.53f, 0.34f),
                new Vector2(0.74f, 0.46f),
                ExitButtonColor,
                out _exitButtonRect);

            return panelRect.gameObject;
        }

        /// <summary>Создаёт кнопку экрана решения и кеширует её картинку и прямоугольник.</summary>
        private static Image CreateDecisionButton(
            Font font,
            RectTransform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            out RectTransform rect)
        {
            rect = CreateRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;

            CreateText("Label", rect, font, label, DecisionButtonFontSize, Vector2.zero, Vector2.one);
            return image;
        }

        /// <summary>Создаёт одну карточку улучшения и кеширует её части для кликов и подсветки.</summary>
        private void BuildUpgradeCard(Font font, RectTransform parent, int index)
        {
            var cardRect = CreateRect(UpgradeCardNamePrefix + (index + 1), parent);
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(UpgradeCardWidth, UpgradeCardHeight);

            var offset = (index - (UpgradeRuleDefaults.ChoiceCount - 1) * 0.5f) *
                         (UpgradeCardWidth + UpgradeCardGap);
            cardRect.anchoredPosition = new Vector2(offset, UpgradeCardOffsetY);

            var image = cardRect.gameObject.AddComponent<Image>();
            image.color = UpgradeCardColor;

            _upgradeCardRects[index] = cardRect;
            _upgradeCardImages[index] = image;

            _upgradeCardTitles[index] = CreateText(
                UpgradeCardTitleObjectName,
                cardRect,
                font,
                string.Empty,
                UpgradeCardTitleFontSize,
                new Vector2(0.06f, 0.68f),
                new Vector2(0.94f, 0.93f));

            _upgradeCardDescriptions[index] = CreateText(
                UpgradeCardDescriptionObjectName,
                cardRect,
                font,
                string.Empty,
                UpgradeCardDescriptionFontSize,
                new Vector2(0.08f, 0.22f),
                new Vector2(0.92f, 0.68f));

            CreateText(
                UpgradeCardHotkeyObjectName,
                cardRect,
                font,
                (index + 1).ToString(),
                UpgradeCardHotkeyFontSize,
                new Vector2(0.42f, 0.04f),
                new Vector2(0.58f, 0.16f));
        }

        /// <summary>Создаёт строку статуса в правом верхнем углу; видимостью управляет UpdateStatus.</summary>
        private Text CreateStatusText(Font font)
        {
            var rect = CreateRect(StatusObjectName, _canvasObject.transform);
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-StatusMargin, -StatusMargin);
            rect.sizeDelta = new Vector2(StatusWidth, StatusHeight);

            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.RoundToInt(StatusFontSize);
            text.text = string.Empty;
            text.alignment = TextAnchor.MiddleRight;
            text.color = Color.white;
            text.raycastTarget = false;
            text.enabled = false;
            return text;
        }

        /// <summary>Кеширует картинку и прямоугольник кнопки панели для подсветки и попадания клика.</summary>
        private static void BindButton(GameObject panel, string buttonObjectName, out Image image, out RectTransform rect)
        {
            var buttonTransform = panel != null ? panel.transform.Find(buttonObjectName) : null;
            var button = buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
            rect = button != null ? button.transform as RectTransform : null;
            image = button != null ? button.targetGraphic as Image : null;

            if (image == null && button != null)
            {
                image = button.GetComponent<Image>();
            }
        }

        /// <summary>
        /// Собирает полноэкранную панель: заголовок, подпись, строка ресурсов и одна или две кнопки.
        /// Вторая кнопка нужна итоговому экрану: «Заново» и «Выйти в меню».
        /// </summary>
        private GameObject CreatePanel(
            string name,
            Font font,
            string title,
            string subtitle,
            string buttonLabel,
            string secondaryButtonLabel,
            out Text titleText,
            out Text subtitleText,
            out Text resourcesText,
            out Text buttonText,
            out Text secondaryButtonText)
        {
            var panelRect = CreateRect(name, _canvasObject.transform);
            Stretch(panelRect);

            var background = panelRect.gameObject.AddComponent<Image>();
            background.color = OverlayColor;

            titleText = CreateText("Title", panelRect, font, title, TitleFontSize, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.82f));
            subtitleText = CreateText("Subtitle", panelRect, font, subtitle, SubtitleFontSize, new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.62f));
            resourcesText = CreateText("Resources", panelRect, font, string.Empty, ResourcesFontSize, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.5f));

            var hasSecondary = !string.IsNullOrEmpty(secondaryButtonLabel);
            buttonText = CreatePanelButton(
                font,
                panelRect,
                PrimaryButtonObjectName,
                buttonLabel,
                hasSecondary ? TwoButtonLeftMin : SingleButtonMin,
                hasSecondary ? TwoButtonLeftMax : SingleButtonMax);

            secondaryButtonText = null;
            if (hasSecondary)
            {
                secondaryButtonText = CreatePanelButton(
                    font,
                    panelRect,
                    SecondaryButtonObjectName,
                    secondaryButtonLabel,
                    TwoButtonRightMin,
                    TwoButtonRightMax);
            }

            return panelRect.gameObject;
        }

        /// <summary>Создаёт кнопку панели с подписью и возвращает её текст.</summary>
        private static Text CreatePanelButton(
            Font font,
            RectTransform panelRect,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var buttonRect = CreateRect(name, panelRect);
            buttonRect.anchorMin = anchorMin;
            buttonRect.anchorMax = anchorMax;
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;

            var buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = ButtonColor;

            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;

            return CreateText("Label", buttonRect, font, label, ButtonFontSize, Vector2.zero, Vector2.one);
        }

        private static Text CreateText(
            string name,
            RectTransform parent,
            Font font,
            string value,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.RoundToInt(fontSize);
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Font LoadFont()
        {
            var font = Resources.GetBuiltinResource<Font>(FontResourceName);
            if (font != null)
            {
                return font;
            }

            font = Resources.GetBuiltinResource<Font>(FallbackFontResourceName);
            if (font == null)
            {
                Debug.LogError(MissingFontMessage);
            }

            return font;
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
