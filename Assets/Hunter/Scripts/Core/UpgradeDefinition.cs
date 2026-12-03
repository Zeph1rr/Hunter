using System;
using UnityEngine;

namespace Hunter.Core
{
    /// <summary>
    /// Карточка улучшения: ключи названия и краткого описания для экрана выбора.
    /// Тексты живут в Resources/translations.json, числовые эффекты задаёт UpgradeEffects.
    /// </summary>
    [Serializable]
    public sealed class UpgradeDefinition
    {
        [SerializeField] private UpgradeId _id;
        [SerializeField] private string _titleKey;
        [SerializeField] private string _descriptionKey;

        /// <summary>Пустой конструктор нужен сериализации Unity.</summary>
        public UpgradeDefinition()
        {
        }

        /// <summary>Создаёт описание улучшения для встроенного каталога.</summary>
        public UpgradeDefinition(UpgradeId id, string titleKey, string descriptionKey)
        {
            _id = id;
            _titleKey = titleKey;
            _descriptionKey = descriptionKey;
        }

        public UpgradeId Id => _id;

        /// <summary>Ключ названия в файле переводов.</summary>
        public string TitleKey => _titleKey;

        /// <summary>Ключ описания в файле переводов.</summary>
        public string DescriptionKey => _descriptionKey;
    }
}
