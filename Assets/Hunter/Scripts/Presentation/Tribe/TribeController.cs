using System;
using Hunter.Core;
using Hunter.Core.Localization;
using Hunter.Core.Progress;
using Hunter.Gameplay.Bootstrap;
using Hunter.Presentation.Progress;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hunter.Presentation.Tribe
{
    /// <summary>
    /// Сцена поселения: кнопки зданий на фоне, модальная карточка здания и переходы.
    /// Ворота поселения ведут на охоту, Ворота в скале сохраняют забег и выходят в меню.
    /// Шатёр охотника и Большой костёр на этом этапе показывают заглушки.
    /// </summary>
    public sealed class TribeController : MonoBehaviour
    {
        private const string MissingControlsMessage =
            "TribeController: не назначены элементы сцены Племени в префабе.";
        private const string NameKey = "tribe.name";
        private const string EmptyName = "—";
        private const string NextHuntKey = "tribe.card.next_hunt";
        private const string ReadyResourcesKey = "tribe.card.ready_resources";
        private const string HunterTentStatusKey = "tribe.card.hunter_tent_status";
        private const string CampfireStatusKey = "tribe.card.campfire_status";
        private const string SaveFailedKey = "tribe.card.save_failed";
        private const string HuntActionKey = "tribe.hunt";
        private const string SaveExitActionKey = "tribe.card.save_exit";
        private const char LineSeparator = '\n';

        [SerializeField] private Text _nameText;
        [SerializeField] private TribeBuildingButton[] _buildingButtons = Array.Empty<TribeBuildingButton>();
        [SerializeField] private GameObject _cardRoot;
        [SerializeField] private Text _cardTitle;
        [SerializeField] private Text _cardDescription;
        [SerializeField] private Text _cardStatus;
        [SerializeField] private Button _cardActionButton;
        [SerializeField] private Text _cardActionLabel;
        [SerializeField] private Button _cardCloseButton;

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
            // Esc закрывает карточку здания, как и кнопка «Закрыть».
            if (_openBuilding != null &&
                Keyboard.current != null &&
                Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseCard();
            }
        }

        /// <summary>Проверяет ссылки префаба один раз и логирует пропуски.</summary>
        private bool EnsureInitialized()
        {
            if (_initialized)
            {
                return true;
            }

            if (_nameText == null ||
                _buildingButtons == null ||
                _buildingButtons.Length == 0 ||
                _cardRoot == null ||
                _cardTitle == null ||
                _cardDescription == null ||
                _cardStatus == null ||
                _cardActionButton == null ||
                _cardActionLabel == null ||
                _cardCloseButton == null)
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

        /// <summary>Перечитывает прогресс забега и обновляет подпись охотника.</summary>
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
        }

        private void OnBuildingClicked(TribeBuildingButton building)
        {
            if (building == null || !EnsureInitialized())
            {
                return;
            }

            _openBuilding = building.Id;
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
            _openBuilding = null;
            _saveFailed = false;

            if (_cardRoot != null)
            {
                _cardRoot.SetActive(false);
            }
        }

        /// <summary>Заполняет карточку текстами выбранного здания.</summary>
        private void RefreshCard()
        {
            if (_openBuilding == null || !EnsureInitialized())
            {
                return;
            }

            var buildingId = _openBuilding.Value;
            _cardTitle.text = LocalizationService.Get(TribeBuildingCatalog.GetTitleKey(buildingId));
            _cardDescription.text = LocalizationService.Get(TribeBuildingCatalog.GetDescriptionKey(buildingId));
            _cardStatus.text = CreateStatusText(buildingId);

            var action = TribeBuildingCatalog.GetAction(buildingId);
            var hasAction = action != TribeBuildingAction.None;
            _cardActionButton.gameObject.SetActive(hasAction);

            if (hasAction)
            {
                var actionKey = action == TribeBuildingAction.Hunt ? HuntActionKey : SaveExitActionKey;
                _cardActionLabel.text = LocalizationService.Get(actionKey);
            }
        }

        /// <summary>Содержимое строки состояния зависит от здания и текущего забега.</summary>
        private string CreateStatusText(BuildingId buildingId)
        {
            switch (buildingId)
            {
                case BuildingId.VillageGate:
                    return CreateVillageGateStatus();

                case BuildingId.RockGate:
                    return _saveFailed ? LocalizationService.Get(SaveFailedKey) : string.Empty;

                case BuildingId.HunterTent:
                    return LocalizationService.Get(HunterTentStatusKey);

                case BuildingId.GreatCampfire:
                    return LocalizationService.Get(CampfireStatusKey);

                default:
                    return string.Empty;
            }
        }

        /// <summary>Номер следующей охоты и напоминание о неистраченных ресурсах.</summary>
        private string CreateVillageGateStatus()
        {
            var huntNumber = _snapshot != null ? _snapshot.HuntNumber : RunRules.FirstHuntNumber;
            var text = LocalizationService.Format(NextHuntKey, huntNumber);

            if (_snapshot == null || (_snapshot.Supplies == 0 && _snapshot.Relics == 0))
            {
                return text;
            }

            return text +
                   LineSeparator +
                   LocalizationService.Format(ReadyResourcesKey, _snapshot.Supplies, _snapshot.Relics);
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
                    SceneManager.LoadScene(SceneNames.Gameplay);
                    break;

                case TribeBuildingAction.SaveAndExit:
                    if (RunSession.TrySaveCurrentRun())
                    {
                        SceneManager.LoadScene(SceneNames.MainMenu);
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
