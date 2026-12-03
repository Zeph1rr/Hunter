using System;
using Hunter.Core.Localization;
using Hunter.Core.Progress;
using Hunter.Presentation.Progress;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Окно загрузки на четыре слота. В обычном режиме выбирает забег для загрузки,
    /// в режиме замены просит подтвердить, какой слот перезаписать новой игрой.
    /// </summary>
    public sealed class LoadGameScreenController : MonoBehaviour
    {
        private const string MissingControlsMessage =
            "LoadGameScreenController: не назначены карточки слотов или кнопки окна загрузки.";
        private const string LoadHintKey = "load.hint";
        private const string ReplaceHintKey = "load.replace_hint";
        private const string ReplaceConfirmKey = "load.replace_confirm";

        [SerializeField] private LoadSlotCardView[] _cards;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _hintText;
        [SerializeField] private GameObject _confirmPanel;
        [SerializeField] private Text _confirmText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _confirmCancelButton;

        private Action<int> _onSlotChosen;
        private Action _onCancel;
        private Action[] _cardActions;
        private bool _replaceMode;
        private bool _initialized;
        private int _pendingSlot = -1;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (!EnsureInitialized())
            {
                return;
            }

            _closeButton.onClick.AddListener(OnCancelClicked);
            _confirmButton.onClick.AddListener(OnConfirmReplace);
            _confirmCancelButton.onClick.AddListener(OnCancelReplace);
        }

        private void OnDisable()
        {
            if (!_initialized)
            {
                return;
            }

            _closeButton.onClick.RemoveListener(OnCancelClicked);
            _confirmButton.onClick.RemoveListener(OnConfirmReplace);
            _confirmCancelButton.onClick.RemoveListener(OnCancelReplace);
        }

        private void Update()
        {
            if (!_initialized || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (_confirmPanel.activeSelf)
            {
                OnCancelReplace();
            }
            else
            {
                OnCancelClicked();
            }
        }

        /// <summary>
        /// Открывает окно. В режиме замены выбор слота означает перезапись и требует подтверждения.
        /// </summary>
        public void Show(bool replaceMode, Action<int> onSlotChosen, Action onCancel)
        {
            _replaceMode = replaceMode;
            _onSlotChosen = onSlotChosen;
            _onCancel = onCancel;
            _pendingSlot = -1;

            gameObject.SetActive(true);

            if (!EnsureInitialized())
            {
                return;
            }

            _confirmPanel.SetActive(false);
            Refresh();
        }

        /// <summary>Закрывает окно и сбрасывает обработчики.</summary>
        public void Hide()
        {
            _onSlotChosen = null;
            _onCancel = null;
            _pendingSlot = -1;
            gameObject.SetActive(false);
        }

        private bool EnsureInitialized()
        {
            if (_initialized)
            {
                return true;
            }

            if (_cards == null || _cards.Length < RunRules.SlotCount ||
                _closeButton == null || _hintText == null ||
                _confirmPanel == null || _confirmText == null ||
                _confirmButton == null || _confirmCancelButton == null)
            {
                Debug.LogError(MissingControlsMessage, this);
                return false;
            }

            _cardActions = new Action[_cards.Length];
            for (var index = 0; index < _cards.Length; index++)
            {
                var cardIndex = index;
                _cardActions[index] = () => OnCardClicked(cardIndex);

                if (_cards[index] != null && _cards[index].Button != null)
                {
                    var action = _cardActions[index];
                    _cards[index].Button.onClick.AddListener(() => action());
                }
            }

            _initialized = true;
            return true;
        }

        private void Refresh()
        {
            var slots = RunSession.ReadSlots();

            for (var index = 0; index < _cards.Length; index++)
            {
                if (_cards[index] == null)
                {
                    continue;
                }

                _cards[index].SetContent(index < slots.Length ? slots[index] : null, _replaceMode);
            }

            _hintText.text = LocalizationService.Get(_replaceMode ? ReplaceHintKey : LoadHintKey);
        }

        private void OnCardClicked(int index)
        {
            var slots = RunSession.ReadSlots();
            if (index < 0 || index >= slots.Length)
            {
                return;
            }

            var slot = slots[index];
            if (!slot.IsOccupied)
            {
                return;
            }

            if (!_replaceMode)
            {
                if (slot.IsLoadable)
                {
                    _onSlotChosen?.Invoke(index);
                }

                return;
            }

            _pendingSlot = index;
            _confirmText.text = LocalizationService.Format(ReplaceConfirmKey, slot.CharacterName);
            _confirmPanel.SetActive(true);
        }

        private void OnConfirmReplace()
        {
            var slot = _pendingSlot;
            _pendingSlot = -1;
            _confirmPanel.SetActive(false);

            if (slot >= 0)
            {
                _onSlotChosen?.Invoke(slot);
            }
        }

        private void OnCancelReplace()
        {
            _pendingSlot = -1;
            _confirmPanel.SetActive(false);
        }

        private void OnCancelClicked()
        {
            _onCancel?.Invoke();
        }
    }
}
