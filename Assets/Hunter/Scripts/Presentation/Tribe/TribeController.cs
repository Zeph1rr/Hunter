using System;
using System.Collections.Generic;
using Hunter.Core;
using Hunter.Core.Localization;
using Hunter.Core.Progress;
using Hunter.Gameplay.Bootstrap;
using Hunter.Gameplay.Components;
using Hunter.Presentation.Progress;
using Hunter.Presentation.UI;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hunter.Presentation.Tribe
{
    /// <summary>
    /// Сцена поселения: кнопки зданий на фоне, модальная карточка здания и переходы.
    /// Ворота поселения ведут на охоту, Ворота в скале сохраняют забег и выходят в меню.
    /// Шатёр вождя строит проекты, Шатёр жрицы покупает постоянные улучшения.
    /// </summary>
    public sealed class TribeController : MonoBehaviour
    {
        private const string MissingControlsMessage =
            "TribeController: не назначены элементы сцены Племени в префабе.";
        private const string NameKey = "tribe.name";
        private const string EmptyName = "—";
        private const string NextHuntKey = "tribe.card.next_hunt";
        private const string ReadyResourcesKey = "tribe.card.ready_resources";
        private const string ShameKey = "tribe.card.shame";
        private const string ResourcesKey = "tribe.card.resources";
        private const string HunterTentStatusKey = "tribe.card.hunter_tent_status";
        private const string CampfireIdleKey = "tribe.card.campfire_idle";
        private const string CampfireBuffKey = "tribe.card.campfire_buff";
        private const string ChiefTentNoProjectsKey = "tribe.card.chief_tent_no_projects";
        private const string BuildLimitKey = "tribe.card.build_limit";
        private const string InsufficientKey = "tribe.card.insufficient";
        private const string ShamanTentStatusKey = "tribe.card.shaman_tent_status";
        private const string KennelsStatusKey = "tribe.card.kennels_status";
        private const string SaveFailedKey = "tribe.card.save_failed";
        private const string QuestStatusKey = "tribe.card.quest_status";
        private const string QuestClaimKey = "tribe.card.quest_claim";
        private const string QuestsDoneKey = "tribe.card.quests_done";
        private const string RewardSuppliesKey = "tribe.card.reward_supplies";
        private const string RewardRelicsKey = "tribe.card.reward_relics";
        private const string StatHuntsKey = "tribe.hunter_tent.hunts";
        private const string StatResultsKey = "tribe.hunter_tent.results";
        private const string StatKillsKey = "tribe.hunter_tent.kills";
        private const string StatRelicsKey = "tribe.hunter_tent.relics";
        private const string HuntActionKey = "tribe.hunt";
        private const string SaveExitActionKey = "tribe.card.save_exit";
        private const string UpgradeRowKey = "tribe.card.upgrade_row";
        private const string ProjectRowKey = "tribe.card.project_row";
        private const char LineSeparator = '\n';

        private const float DescriptionWidth = 860f;
        private const float DescriptionNormalY = 105f;
        private const float DescriptionNormalHeight = 170f;
        private const float DescriptionRowsY = 145f;
        private const float DescriptionRowsHeight = 90f;
        private const float StatusWidth = 860f;
        private const float StatusNormalY = -25f;
        private const float StatusNormalHeight = 120f;
        private const float StatusRowsY = -160f;
        private const float StatusRowsHeight = 66f;
        private const float RowWidth = 860f;
        private const float RowAreaY = -25f;
        private const float RowAreaHeight = 190f;
        private const float RowHeight = 43f;
        private const float RowSpacing = 3f;

        [SerializeField] private Text _nameText;
        [SerializeField] private Text _suppliesText;
        [SerializeField] private Text _relicsText;
        [SerializeField] private GameObject _campfireEventIndicator;
        [SerializeField] private TribeBuildingButton[] _buildingButtons = Array.Empty<TribeBuildingButton>();
        [SerializeField] private GameObject _cardRoot;
        [SerializeField] private Text _cardTitle;
        [SerializeField] private Text _cardDescription;
        [SerializeField] private Text _cardStatus;
        [SerializeField] private Button _cardActionButton;
        [SerializeField] private Text _cardActionLabel;
        [SerializeField] private Button _cardCloseButton;
        [SerializeField] private RectTransform _cardRows;
        [SerializeField] private TribeCardRow _cardRowTemplate;

        private readonly List<TribeCardRow> _rows = new List<TribeCardRow>();
        private RunSnapshot _snapshot;
        private BuildingId? _openBuilding;
        private bool _saveFailed;
        private bool _initialized;

        private void Start()
        {
            RefreshAll();
            CloseCard();
        }

        private void OnEnable()
        {
            if (!EnsureInitialized())
            {
                return;
            }

            for (var index = 0; index < _buildingButtons.Length; index++)
            {
                var building = _buildingButtons[index];
                if (building != null)
                {
                    building.Button.onClick.AddListener(() => OnBuildingClicked(building));
                }
            }

            _cardActionButton.onClick.AddListener(OnCardActionClicked);
            _cardCloseButton.onClick.AddListener(CloseCard);
            LocalizationService.LanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;

            if (!_initialized)
            {
                return;
            }

            for (var index = 0; index < _buildingButtons.Length; index++)
            {
                var building = _buildingButtons[index];
                if (building != null)
                {
                    building.Button.onClick.RemoveAllListeners();
                }
            }

            _cardActionButton.onClick.RemoveListener(OnCardActionClicked);
            _cardCloseButton.onClick.RemoveListener(CloseCard);
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            // Esc закрывает карточку здания, а если карточек нет — открывает сохранение и выход.
            if (_openBuilding != null)
            {
                CloseCard();
                return;
            }

            OpenBuilding(BuildingId.RockGate);
        }

        /// <summary>Проверяет ссылки префаба один раз и логирует пропуски.</summary>
        private bool EnsureInitialized()
        {
            if (_initialized)
            {
                return true;
            }

            if (_nameText == null ||
                _suppliesText == null ||
                _relicsText == null ||
                _campfireEventIndicator == null ||
                _buildingButtons == null ||
                _buildingButtons.Length == 0 ||
                _cardRoot == null ||
                _cardTitle == null ||
                _cardDescription == null ||
                _cardStatus == null ||
                _cardActionButton == null ||
                _cardActionLabel == null ||
                _cardCloseButton == null ||
                _cardRows == null ||
                _cardRowTemplate == null ||
                _cardRowTemplate.Button == null ||
                _cardRowTemplate.Label == null)
            {
                Debug.LogError(MissingControlsMessage, this);
                return false;
            }

            for (var index = 0; index < _buildingButtons.Length; index++)
            {
                if (_buildingButtons[index] == null || _buildingButtons[index].Button == null)
                {
                    Debug.LogError(MissingControlsMessage, this);
                    return false;
                }
            }

            _initialized = true;
            return true;
        }

        private void OnLanguageChanged()
        {
            RefreshAll();

            if (_openBuilding != null)
            {
                RefreshCard();
            }
        }

        /// <summary>Перечитывает прогресс забега, подпись охотника и видимость зданий.</summary>
        private void RefreshAll()
        {
            if (!EnsureInitialized())
            {
                return;
            }

            _snapshot = ReadSnapshot();
            var characterName = _snapshot != null && _snapshot.CharacterName.Length > 0
                ? _snapshot.CharacterName
                : EmptyName;

            _nameText.text = LocalizationService.Format(NameKey, characterName);
            RefreshResourceCounters();
            RefreshCampfireIndicator();
            RefreshBuildingButtons();
        }

        /// <summary>Числа в углу сцены: Припасы и Реликвии текущего забега.</summary>
        private void RefreshResourceCounters()
        {
            _suppliesText.text = (_snapshot != null ? _snapshot.Supplies : 0).ToString();
            _relicsText.text = (_snapshot != null ? _snapshot.Relics : 0).ToString();
        }

        /// <summary>Знак над костром горит, пока событие ждёт ответа.</summary>
        private void RefreshCampfireIndicator()
        {
            _campfireEventIndicator.SetActive(CampfireEventRules.IsActive(_snapshot));
        }

        /// <summary>
        /// В первый визит видны стартовые здания. Шатёр вождя появляется после двух охот,
        /// остальные проекты — только после постройки.
        /// </summary>
        private void RefreshBuildingButtons()
        {
            for (var index = 0; index < _buildingButtons.Length; index++)
            {
                var building = _buildingButtons[index];
                if (building != null)
                {
                    building.gameObject.SetActive(IsBuildingVisible(building.Id));
                }
            }
        }

        private bool IsBuildingVisible(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.VillageGate:
                case BuildingId.RockGate:
                case BuildingId.GreatCampfire:
                case BuildingId.HunterTent:
                    return true;

                case BuildingId.ChiefTent:
                    return TribeBuildingRules.IsChiefTentUnlocked(_snapshot);

                default:
                    return TribeBuildingRules.IsBuilt(_snapshot, id);
            }
        }

        private void OnBuildingClicked(TribeBuildingButton building)
        {
            if (building == null)
            {
                return;
            }

            OpenBuilding(building.Id);
        }

        /// <summary>Открывает карточку здания и ставит фокус на «Закрыть».</summary>
        private void OpenBuilding(BuildingId buildingId)
        {
            if (!EnsureInitialized())
            {
                return;
            }

            _openBuilding = buildingId;
            _saveFailed = false;
            RefreshCard();

            _cardRoot.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_cardCloseButton.gameObject);
            }
        }

        private void CloseCard()
        {
            ClearRows();
            _openBuilding = null;
            _saveFailed = false;

            if (_cardRoot != null)
            {
                _cardRoot.SetActive(false);
            }
        }

        /// <summary>Заполняет карточку текстами выбранного здания и списком действий.</summary>
        private void RefreshCard()
        {
            if (_openBuilding == null || !EnsureInitialized())
            {
                return;
            }

            ClearRows();

            var buildingId = _openBuilding.Value;
            _cardTitle.text = LocalizationService.Get(TribeBuildingCatalog.GetTitleKey(buildingId));
            _cardDescription.text = CreateDescription(buildingId);

            var action = TribeBuildingCatalog.GetAction(buildingId);
            var hasAction = action != TribeBuildingAction.None;
            _cardActionButton.gameObject.SetActive(hasAction);

            if (hasAction)
            {
                var actionKey = action == TribeBuildingAction.Hunt ? HuntActionKey : SaveExitActionKey;
                _cardActionLabel.text = LocalizationService.Get(actionKey);
            }

            var hasRows = FillRows(buildingId);
            ApplyCardLayout(hasRows);
            _cardStatus.text = CreateStatusText(buildingId, hasRows);
        }

        /// <summary>
        /// Карточки со списком строк поднимают описание и опускают строку состояния,
        /// чтобы список поместился между ними.
        /// </summary>
        private void ApplyCardLayout(bool hasRows)
        {
            var description = _cardDescription.rectTransform;
            description.anchoredPosition = new Vector2(0f, hasRows ? DescriptionRowsY : DescriptionNormalY);
            description.sizeDelta = new Vector2(
                DescriptionWidth,
                hasRows ? DescriptionRowsHeight : DescriptionNormalHeight);

            var status = _cardStatus.rectTransform;
            status.anchoredPosition = new Vector2(0f, hasRows ? StatusRowsY : StatusNormalY);
            status.sizeDelta = new Vector2(StatusWidth, hasRows ? StatusRowsHeight : StatusNormalHeight);

            _cardRows.anchoredPosition = new Vector2(0f, RowAreaY);
            _cardRows.sizeDelta = new Vector2(RowWidth, RowAreaHeight);
            _cardRows.gameObject.SetActive(hasRows);
        }

        /// <summary>
        /// Описание здания. В Шатре вождя его место занимает текст текущего задания:
        /// так длинное описание задания помещается в карточку со строками.
        /// </summary>
        private string CreateDescription(BuildingId buildingId)
        {
            if (buildingId == BuildingId.GreatCampfire)
            {
                var campfireEvent = CampfireEventRules.GetActive(_snapshot);
                return campfireEvent == null
                    ? LocalizationService.Get(TribeBuildingCatalog.GetDescriptionKey(buildingId))
                    : LocalizationService.Get(campfireEvent.DescriptionKey);
            }

            if (buildingId != BuildingId.ChiefTent || _snapshot == null)
            {
                return LocalizationService.Get(TribeBuildingCatalog.GetDescriptionKey(buildingId));
            }

            if (TribeQuestRules.IsFinished(_snapshot))
            {
                return LocalizationService.Get(QuestsDoneKey);
            }

            var definition = TribeQuestRules.GetActive(_snapshot);
            return definition == null
                ? LocalizationService.Get(TribeBuildingCatalog.GetDescriptionKey(buildingId))
                : LocalizationService.Get(definition.DescriptionKey);
        }

        /// <summary>Строки карточки; true, если строки есть.</summary>
        private bool FillRows(BuildingId buildingId)
        {
            switch (buildingId)
            {
                case BuildingId.GreatCampfire:
                    return FillCampfireRows();

                case BuildingId.ChiefTent:
                    return FillChiefTentRows();

                case BuildingId.HunterTent:
                    return FillHunterTentRows();

                case BuildingId.PriestessTent:
                    return FillPriestessRows();

                default:
                    return false;
            }
        }

        /// <summary>Варианты ответа на событие костра; недоступные строки не нажимаются.</summary>
        private bool FillCampfireRows()
        {
            if (_snapshot == null)
            {
                return false;
            }

            var definition = CampfireEventRules.GetActive(_snapshot);
            if (definition == null)
            {
                return false;
            }

            for (var index = 0; index < definition.Options.Count; index++)
            {
                var option = definition.Options[index];
                var affordable = CampfireEventRules.IsOptionAvailable(_snapshot, option);
                var label = LocalizationService.Get(option.TextKey);

                if (!affordable)
                {
                    label = AppendHint(label, LocalizationService.Get(InsufficientKey));
                }

                var capturedIndex = index;
                AddRow(label, affordable, () => OnCampfireOptionSelected(capturedIndex));
            }

            return definition.Options.Count > 0;
        }

        /// <summary>Проекты вождя: доступные по победам и ещё не построенные.</summary>
        private bool FillChiefTentRows()
        {
            if (_snapshot == null)
            {
                return false;
            }

            var canBuild = TribeBuildingRules.CanBuildThisHunt(_snapshot);
            var hasRows = FillQuestRow();

            for (var index = 0; index < TribeBuildingRules.ProjectOrder.Length; index++)
            {
                var projectId = TribeBuildingRules.ProjectOrder[index];
                if (!TribeBuildingRules.IsProjectAvailable(_snapshot, projectId))
                {
                    continue;
                }

                hasRows = true;
                TribeBuildingRules.TryGetCost(projectId, out var supplies, out var relics);
                var affordable = _snapshot.Supplies >= supplies && _snapshot.Relics >= relics;

                var label = LocalizationService.Format(
                    ProjectRowKey,
                    LocalizationService.Get(TribeBuildingCatalog.GetTitleKey(projectId)),
                    supplies,
                    relics);

                if (!canBuild)
                {
                    label = AppendHint(label, LocalizationService.Get(BuildLimitKey));
                }
                else if (!affordable)
                {
                    label = AppendHint(label, LocalizationService.Get(InsufficientKey));
                }

                var capturedId = projectId;
                AddRow(label, canBuild && affordable, () => OnProjectSelected(capturedId));
            }

            return hasRows;
        }

        /// <summary>Строка получения награды, когда текущее задание вождя выполнено.</summary>
        private bool FillQuestRow()
        {
            if (_snapshot == null || !TribeQuestRules.IsComplete(_snapshot))
            {
                return false;
            }

            var definition = TribeQuestRules.GetActive(_snapshot);
            if (definition == null)
            {
                return false;
            }

            var label = LocalizationService.Format(QuestClaimKey, CreateRewardText(definition));
            AddRow(label, true, OnQuestRewardClaimed);
            return true;
        }

        /// <summary>
        /// Статистика забега и трофеи: четыре строки, в которых видны все шесть счётчиков.
        /// Строки только для чтения и не нажимаются.
        /// </summary>
        private bool FillHunterTentRows()
        {
            if (_snapshot == null)
            {
                return false;
            }

            AddRow(LocalizationService.Format(StatHuntsKey, _snapshot.CompletedHunts), false, null);
            AddRow(
                LocalizationService.Format(
                    StatResultsKey,
                    _snapshot.Victories,
                    _snapshot.Defeats),
                false,
                null);
            AddRow(
                LocalizationService.Format(
                    StatKillsKey,
                    _snapshot.EnemiesKilled,
                    _snapshot.BossesKilled),
                false,
                null);
            AddRow(LocalizationService.Format(StatRelicsKey, _snapshot.RelicsCollected), false, null);
            return true;
        }

        /// <summary>Улучшения жрицы: четыре параметра с растущей ценой.</summary>
        private bool FillPriestessRows()
        {
            if (_snapshot == null)
            {
                return false;
            }

            var definitions = PriestessUpgradeCatalog.All;
            for (var index = 0; index < definitions.Count; index++)
            {
                var definition = definitions[index];
                var level = GetUpgradeLevel(definition.Id);
                var cost = PriestessUpgradeRules.GetCost(level);
                var affordable = _snapshot.Supplies >= cost;

                var label = LocalizationService.Format(
                    UpgradeRowKey,
                    LocalizationService.Get(definition.TitleKey),
                    LocalizationService.Get(definition.DescriptionKey),
                    level,
                    level + 1,
                    cost);

                if (!affordable)
                {
                    label = AppendHint(label, LocalizationService.Get(InsufficientKey));
                }

                var capturedId = definition.Id;
                AddRow(label, affordable, () => OnUpgradeSelected(capturedId));
            }

            return definitions.Count > 0;
        }

        private void AddRow(string label, bool interactable, UnityAction onClick)
        {
            var row = Instantiate(_cardRowTemplate, _cardRows);
            row.gameObject.SetActive(true);

            // Строки идут сверху вниз: шаблон не использует LayoutGroup,
            // поэтому положение считается от числа уже добавленных строк.
            var rect = (RectTransform)row.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(RowWidth, RowHeight);
            rect.anchoredPosition = new Vector2(0f, -_rows.Count * (RowHeight + RowSpacing));

            row.Label.text = label;
            row.Button.interactable = interactable;

            if (interactable && onClick != null)
            {
                row.Button.onClick.AddListener(onClick);
            }

            _rows.Add(row);
        }

        private void ClearRows()
        {
            for (var index = 0; index < _rows.Count; index++)
            {
                var row = _rows[index];
                if (row == null)
                {
                    continue;
                }

                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }

            _rows.Clear();

            if (_cardRows != null)
            {
                _cardRows.gameObject.SetActive(false);
            }
        }

        /// <summary>Текст состояния зависит от здания, забега и результата сохранения.</summary>
        private string CreateStatusText(BuildingId buildingId, bool hasRows)
        {
            var prefix = _saveFailed ? LocalizationService.Get(SaveFailedKey) : string.Empty;

            switch (buildingId)
            {
                case BuildingId.VillageGate:
                    return Combine(prefix, CreateVillageGateStatus());

                case BuildingId.RockGate:
                    return prefix;

                case BuildingId.HunterTent:
                    return Combine(prefix, LocalizationService.Get(HunterTentStatusKey));

                case BuildingId.GreatCampfire:
                    return Combine(prefix, CreateCampfireStatus());

                case BuildingId.ChiefTent:
                    return Combine(prefix, CreateChiefTentStatus(hasRows));

                case BuildingId.PriestessTent:
                    return Combine(prefix, CreateResourcesLine());

                case BuildingId.ShamanTent:
                    return Combine(prefix, LocalizationService.Get(ShamanTentStatusKey));

                case BuildingId.Kennels:
                    return Combine(prefix, LocalizationService.Get(KennelsStatusKey));

                default:
                    return prefix;
            }
        }

        /// <summary>Номер следующей охоты, напоминание о неистраченных ресурсах и «Позор племени».</summary>
        private string CreateVillageGateStatus()
        {
            var huntNumber = _snapshot != null ? _snapshot.HuntNumber : RunRules.FirstHuntNumber;
            var text = LocalizationService.Format(NextHuntKey, huntNumber);

            if (_snapshot != null && _snapshot.ShameActive)
            {
                text = Combine(text, LocalizationService.Get(ShameKey));
            }

            if (_snapshot == null || (_snapshot.Supplies == 0 && _snapshot.Relics == 0))
            {
                return text;
            }

            return text +
                   LineSeparator +
                   LocalizationService.Format(ReadyResourcesKey, _snapshot.Supplies, _snapshot.Relics);
        }

        /// <summary>Текущие ресурсы, задание вождя и причина, по которой строить нельзя.</summary>
        private string CreateChiefTentStatus(bool hasRows)
        {
            if (_snapshot == null)
            {
                return string.Empty;
            }

            var resources = CreateResourcesLine();
            if (TribeQuestRules.IsFinished(_snapshot))
            {
                // Цепочка пройдена: подсказки о проектах больше не нужны.
                return resources;
            }

            var definition = TribeQuestRules.GetActive(_snapshot);
            if (definition != null)
            {
                var header = LocalizationService.Format(
                    QuestStatusKey,
                    LocalizationService.Get(definition.TitleKey),
                    TribeQuestRules.GetProgress(_snapshot),
                    definition.Target);

                // Название и прогресс задания — в состоянии, его описание — на месте описания здания.
                return Combine(header, resources);
            }

            if (!hasRows)
            {
                // Подсказка о лимите и нехватке ресурсов уже стоит в строках проектов.
                return Combine(resources, LocalizationService.Get(ChiefTentNoProjectsKey));
            }

            return resources;
        }

        /// <summary>Ресурсы и активный бафф; без события костёр подсказывает, когда ждать новое.</summary>
        private string CreateCampfireStatus()
        {
            if (_snapshot == null)
            {
                return string.Empty;
            }

            var resources = CreateResourcesLine();
            if (_snapshot.CampfireBuffHuntsLeft > 0 && _snapshot.CampfireBuffId != CampfireBuffId.None)
            {
                var titleKey = CampfireBuffRules.GetTitleKey(_snapshot.CampfireBuffId);
                var buff = LocalizationService.Format(CampfireBuffKey, LocalizationService.Get(titleKey));
                return Combine(resources, buff);
            }

            if (!CampfireEventRules.IsActive(_snapshot))
            {
                return Combine(resources, LocalizationService.Get(CampfireIdleKey));
            }

            return resources;
        }

        private string CreateResourcesLine()
        {
            return _snapshot == null
                ? string.Empty
                : LocalizationService.Format(ResourcesKey, _snapshot.Supplies, _snapshot.Relics);
        }

        private int GetUpgradeLevel(UpgradeId id)
        {
            if (_snapshot == null)
            {
                return 0;
            }

            for (var index = 0; index < _snapshot.Upgrades.Count; index++)
            {
                var upgrade = _snapshot.Upgrades[index];
                if (upgrade.UpgradeId == (int)id)
                {
                    return upgrade.Level;
                }
            }

            return 0;
        }

        /// <summary>Покупка одного уровня улучшения жрицы.</summary>
        private void OnUpgradeSelected(UpgradeId id)
        {
            if (_snapshot == null)
            {
                return;
            }

            var level = GetUpgradeLevel(id);
            var cost = PriestessUpgradeRules.GetCost(level);
            if (_snapshot.Supplies < cost)
            {
                return;
            }

            if (!TryGetRun(out var entityManager, out var runEntity))
            {
                return;
            }

            AddUpgradeLevel(entityManager, runEntity, id);

            var run = entityManager.GetComponentData<RunProgress>(runEntity);
            run.Supplies -= cost;
            entityManager.SetComponentData(runEntity, run);

            PersistAndRefresh();
        }

        /// <summary>Добавляет уровень постоянного улучшения, создавая запись при первой покупке.</summary>
        private static void AddUpgradeLevel(EntityManager entityManager, Entity runEntity, UpgradeId id)
        {
            var upgrades = entityManager.GetBuffer<RunUpgradeLevelElement>(runEntity);
            for (var index = 0; index < upgrades.Length; index++)
            {
                if (upgrades[index].Id != id)
                {
                    continue;
                }

                var element = upgrades[index];
                element.Level += 1;
                upgrades[index] = element;
                return;
            }

            upgrades.Add(new RunUpgradeLevelElement { Id = id, Level = 1 });
        }

        /// <summary>
        /// Ответ на событие костра: ресурсы, постоянное улучшение и временный бафф.
        /// Событие снимается, забег сразу пишется в файл.
        /// </summary>
        private void OnCampfireOptionSelected(int optionIndex)
        {
            if (_snapshot == null)
            {
                return;
            }

            var definition = CampfireEventRules.GetActive(_snapshot);
            if (definition == null || optionIndex < 0 || optionIndex >= definition.Options.Count)
            {
                return;
            }

            var option = definition.Options[optionIndex];
            if (!CampfireEventRules.IsOptionAvailable(_snapshot, option))
            {
                return;
            }

            if (!TryGetRun(out var entityManager, out var runEntity))
            {
                return;
            }

            var run = entityManager.GetComponentData<RunProgress>(runEntity);
            run.Supplies = CampfireEventRules.ApplyDelta(run.Supplies, option.SuppliesDelta);
            run.Relics = CampfireEventRules.ApplyDelta(run.Relics, option.RelicsDelta);
            entityManager.SetComponentData(runEntity, run);

            if (option.PermanentUpgrade.HasValue)
            {
                AddUpgradeLevel(entityManager, runEntity, option.PermanentUpgrade.Value);
            }

            var hasCampfire = entityManager.HasComponent<RunCampfire>(runEntity);
            var campfire = hasCampfire
                ? entityManager.GetComponentData<RunCampfire>(runEntity)
                : default;

            if (option.BuffId != CampfireBuffId.None)
            {
                campfire.BuffId = option.BuffId;
                campfire.BuffHuntsLeft = CampfireBuffRules.DurationHunts;
            }

            campfire.EventIndex = CampfireEventRules.NoEventIndex;

            if (hasCampfire)
            {
                entityManager.SetComponentData(runEntity, campfire);
            }
            else
            {
                entityManager.AddComponentData(runEntity, campfire);
            }

            PersistAndRefresh();
        }

        /// <summary>Постройка проекта вождя: списание ресурсов и запись в буфер зданий.</summary>
        private void OnProjectSelected(BuildingId id)
        {
            if (_snapshot == null ||
                !TribeBuildingRules.CanBuildThisHunt(_snapshot) ||
                !TribeBuildingRules.IsProjectAvailable(_snapshot, id) ||
                !TribeBuildingRules.TryGetCost(id, out var supplies, out var relics) ||
                _snapshot.Supplies < supplies ||
                _snapshot.Relics < relics)
            {
                return;
            }

            if (!TryGetRun(out var entityManager, out var runEntity))
            {
                return;
            }

            entityManager.GetBuffer<RunBuilding>(runEntity).Add(new RunBuilding { Id = id });

            var run = entityManager.GetComponentData<RunProgress>(runEntity);
            run.Supplies -= supplies;
            run.Relics -= relics;
            run.LastBuildHuntNumber = run.HuntNumber;
            entityManager.SetComponentData(runEntity, run);

            PersistAndRefresh();
        }

        /// <summary>Награда за выполненное задание: ресурсы и переход к следующему заданию.</summary>
        private void OnQuestRewardClaimed()
        {
            if (_snapshot == null || !TribeQuestRules.IsComplete(_snapshot))
            {
                return;
            }

            var definition = TribeQuestRules.GetActive(_snapshot);
            if (definition == null || !TryGetRun(out var entityManager, out var runEntity))
            {
                return;
            }

            if (!entityManager.HasComponent<RunQuest>(runEntity))
            {
                return;
            }

            var run = entityManager.GetComponentData<RunProgress>(runEntity);
            run.Supplies += definition.RewardSupplies;
            run.Relics += definition.RewardRelics;
            entityManager.SetComponentData(runEntity, run);

            var quest = entityManager.GetComponentData<RunQuest>(runEntity);
            quest.ActiveQuestIndex += 1;
            quest.Progress = 0;
            quest.VictoryTarget = TribeQuestRules.GetVictoryTarget(quest.ActiveQuestIndex);
            entityManager.SetComponentData(runEntity, quest);

            PersistAndRefresh();
        }

        /// <summary>Пишет забег в файл и перерисовывает сцену с карточкой.</summary>
        private void PersistAndRefresh()
        {
            _saveFailed = !RunSession.TrySaveCurrentRun();
            RefreshAll();
            RefreshCard();
        }

        private static bool TryGetRun(out EntityManager entityManager, out Entity runEntity)
        {
            entityManager = default;
            runEntity = Entity.Null;

            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                return false;
            }

            entityManager = world.EntityManager;
            runEntity = RunStateFactory.Find(entityManager);
            return runEntity != Entity.Null;
        }

        private static string AppendHint(string label, string hint)
        {
            return string.IsNullOrEmpty(hint) ? label : label + " · " + hint;
        }

        /// <summary>Награда без нулевых частей: «30 Припасов» или «4 Реликвии».</summary>
        private static string CreateRewardText(TribeQuestDefinition definition)
        {
            var parts = new List<string>(2);
            if (definition.RewardSupplies > 0)
            {
                parts.Add(LocalizationService.Format(RewardSuppliesKey, definition.RewardSupplies));
            }

            if (definition.RewardRelics > 0)
            {
                parts.Add(LocalizationService.Format(RewardRelicsKey, definition.RewardRelics));
            }

            return string.Join(", ", parts.ToArray());
        }

        private static string Combine(string first, string second)
        {
            if (string.IsNullOrEmpty(first))
            {
                return second;
            }

            if (string.IsNullOrEmpty(second))
            {
                return first;
            }

            return first + LineSeparator + second;
        }

        private void OnCardActionClicked()
        {
            if (_openBuilding == null)
            {
                return;
            }

            switch (TribeBuildingCatalog.GetAction(_openBuilding.Value))
            {
                case TribeBuildingAction.Hunt:
                    SceneLoader.Load(SceneNames.Gameplay);
                    break;

                case TribeBuildingAction.SaveAndExit:
                    if (RunSession.TrySaveCurrentRun())
                    {
                        SceneLoader.Load(SceneNames.MainMenu);
                    }
                    else
                    {
                        // Сохранение не удалось: игрок остаётся в Племени и видит ошибку.
                        _saveFailed = true;
                        RefreshCard();
                    }

                    break;
            }
        }

        private static RunSnapshot ReadSnapshot()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            return world != null ? RunStateFactory.CreateSnapshot(world.EntityManager) : null;
        }
    }
}
