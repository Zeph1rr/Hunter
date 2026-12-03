using Hunter.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Подпись, которая берёт текст из файла переводов по ключу.
    /// При смене языка уже нарисованный текст обновляется сразу, без перезагрузки сцены.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _key;

        /// <summary>Писать прописными: заголовки в макете набраны заглавными в обоих языках.</summary>
        [SerializeField] private bool _uppercase;

        private Text _label;

        /// <summary>Ключ строки в файле переводов.</summary>
        public string Key => _key;

        private void Awake()
        {
            _label = GetComponent<Text>();
        }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += OnLanguageChanged;
            Apply();
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged()
        {
            Apply();
        }

        /// <summary>
        /// Меняет ключ и сразу показывает перевод: нужно подписям, собранным в рантайме.
        /// Регистр по умолчанию остаётся таким, какой задан в префабе.
        /// </summary>
        public void SetKey(string key, bool? uppercase = null)
        {
            _key = key;
            if (uppercase.HasValue)
            {
                _uppercase = uppercase.Value;
            }

            Apply();
        }

        /// <summary>Подставляет перевод текущего языка.</summary>
        private void Apply()
        {
            if (_label == null)
            {
                _label = GetComponent<Text>();
            }

            if (_label == null || string.IsNullOrEmpty(_key))
            {
                return;
            }

            var value = LocalizationService.Get(_key);
            _label.text = _uppercase ? value.ToUpperInvariant() : value;
        }
    }
}
