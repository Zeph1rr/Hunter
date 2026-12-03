using System;
using Hunter.Core.Localization;
using Hunter.Core.Progress;
using Hunter.Presentation.Progress;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Окно имени персонажа перед новой игрой. Проверяет длину и уникальность имени,
    /// а при заполненных слотах передаёт решение окну загрузки в режиме замены.
    /// </summary>
    public sealed class CharacterNameScreenController : MonoBehaviour
    {
        private const string MissingControlsMessage =
            "CharacterNameScreenController: не назначены элементы окна имени в префабе.";
        private const string NameTakenKey = "character_name.taken";
        private const string NameFormatKey = "character_name.hint";

        [SerializeField] private InputField _nameInput;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Text _hintText;

        private Action<string> _onConfirm;
        private Action<string> _onSlotsFull;
        private Action _onCancel;
        private bool _initialized;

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

            _nameInput.onValueChanged.AddListener(OnNameChanged);
            _nameInput.onSubmit.AddListener(OnNameSubmitted);
            _startButton.onClick.AddListener(OnStartClicked);
            _cancelButton.onClick.AddListener(OnCancelClicked);

            RefreshState();
        }

        private void OnDisable()
        {
            if (!_initialized)
            {
                return;
            }

            _nameInput.onValueChanged.RemoveListener(OnNameChanged);
            _nameInput.onSubmit.RemoveListener(OnNameSubmitted);
            _startButton.onClick.RemoveListener(OnStartClicked);
            _cancelButton.onClick.RemoveListener(OnCancelClicked);
        }

        private void Update()
        {
            // Esc закрывает окно так же, как «Отмена».
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                OnCancelClicked();
            }
        }

        /// <summary>
        /// Открывает окно. onConfirm получает готовое имя, onSlotsFull — имя,
        /// когда свободных слотов нет и нужно выбрать заменяемый.
        /// </summary>
        public void Show(
            Action<string> onConfirm,
            Action<string> onSlotsFull,
            Action onCancel)
        {
            _onConfirm = onConfirm;
            _onSlotsFull = onSlotsFull;
            _onCancel = onCancel;

            gameObject.SetActive(true);

            if (!EnsureInitialized())
            {
                return;
            }

            _nameInput.SetTextWithoutNotify(string.Empty);
            RefreshState();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_nameInput.gameObject);
            }
        }

        /// <summary>Закрывает окно и сбрасывает обработчики.</summary>
        public void Hide()
        {
            _onConfirm = null;
            _onSlotsFull = null;
            _onCancel = null;
            gameObject.SetActive(false);
        }

        private bool EnsureInitialized()
        {
            if (_initialized)
            {
                return true;
            }

            if (_nameInput == null || _startButton == null || _cancelButton == null || _hintText == null)
            {
                Debug.LogError(MissingControlsMessage, this);
                return false;
            }

            _nameInput.characterLimit = RunRules.MaxNameLength;
            _initialized = true;
            return true;
        }

        private void OnNameChanged(string _)
        {
            RefreshState();
        }

        private void OnNameSubmitted(string _)
        {
            OnStartClicked();
        }

        private void OnStartClicked()
        {
            var name = GetNormalizedName();
            if (!CharacterNameRules.IsValid(name) || RunSession.IsNameTaken(name))
            {
                RefreshState();
                return;
            }

            if (RunSession.FindFreeSlot() >= 0)
            {
                _onConfirm?.Invoke(name);
                return;
            }

            _onSlotsFull?.Invoke(name);
        }

        private void OnCancelClicked()
        {
            _onCancel?.Invoke();
        }

        private void RefreshState()
        {
            if (!_initialized)
            {
                return;
            }

            var name = GetNormalizedName();
            var valid = CharacterNameRules.IsValid(name);
            var taken = valid && RunSession.IsNameTaken(name);

            _startButton.interactable = valid && !taken;

            if (taken)
            {
                _hintText.text = LocalizationService.Get(NameTakenKey);
            }
            else
            {
                _hintText.text = LocalizationService.Format(NameFormatKey, RunRules.MaxNameLength);
            }
        }

        private string GetNormalizedName()
        {
            return CharacterNameRules.Normalize(_nameInput.text);
        }
    }
}
