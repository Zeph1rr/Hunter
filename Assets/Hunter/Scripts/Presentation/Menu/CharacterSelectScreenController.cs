using System;
using Hunter.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Экран выбора персонажа перед новой игрой. Показывает всех персонажей каталога,
    /// выбрать можно только открытых; выбор передаётся окну имени.
    /// </summary>
    public sealed class CharacterSelectScreenController : MonoBehaviour
    {
        private const string MissingControlsMessage =
            "CharacterSelectScreenController: не назначены карточки персонажей или кнопка «Назад» в префабе.";

        [SerializeField] private CharacterSlotCardView[] _cards;
        [SerializeField] private Button _backButton;

        private Action<CharacterId> _onConfirm;
        private Action _onCancel;
        private UnityAction[] _cardActions;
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

            _backButton.onClick.AddListener(OnBackClicked);
            Refresh();
        }

        private void OnDisable()
        {
            if (!_initialized)
            {
                return;
            }

            _backButton.onClick.RemoveListener(OnBackClicked);
        }

        private void Update()
        {
            // Esc закрывает экран так же, как «Назад».
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                OnBackClicked();
            }
        }

        /// <summary>Открывает экран; onConfirm получает выбранного персонажа.</summary>
        public void Show(Action<CharacterId> onConfirm, Action onCancel)
        {
            _onConfirm = onConfirm;
            _onCancel = onCancel;

            gameObject.SetActive(true);

            if (!EnsureInitialized())
            {
                return;
            }

            Refresh();
        }

        /// <summary>Закрывает экран и сбрасывает обработчики.</summary>
        public void Hide()
        {
            _onConfirm = null;
            _onCancel = null;
            gameObject.SetActive(false);
        }

        private bool EnsureInitialized()
        {
            if (_initialized)
            {
                return true;
            }

            if (_cards == null || _cards.Length != CharacterCatalog.Count || _backButton == null)
            {
                Debug.LogError(MissingControlsMessage, this);
                return false;
            }

            _cardActions = new UnityAction[_cards.Length];
            for (var index = 0; index < _cards.Length; index++)
            {
                if (_cards[index] == null || _cards[index].Button == null)
                {
                    Debug.LogError(MissingControlsMessage, this);
                    return false;
                }

                var cardIndex = index;
                _cardActions[index] = () => OnCardClicked(cardIndex);
                _cards[index].Button.onClick.AddListener(_cardActions[index]);
            }

            _initialized = true;
            return true;
        }

        private void Refresh()
        {
            for (var index = 0; index < _cards.Length; index++)
            {
                _cards[index].SetContent(CharacterCatalog.GetAt(index));
            }
        }

        private void OnCardClicked(int index)
        {
            if (index < 0 || index >= CharacterCatalog.Count)
            {
                return;
            }

            var definition = CharacterCatalog.GetAt(index);
            if (!definition.IsAvailable)
            {
                return;
            }

            _onConfirm?.Invoke(definition.Id);
        }

        private void OnBackClicked()
        {
            _onCancel?.Invoke();
        }
    }
}
