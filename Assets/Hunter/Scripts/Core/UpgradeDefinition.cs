using System;
using UnityEngine;

namespace Hunter.Core
{
    /// <summary>
    /// Текстовая карточка улучшения: название и краткое описание для экрана выбора.
    /// Числовые эффекты задаёт UpgradeEffects, поэтому описание хранится рядом с ним.
    /// </summary>
    [Serializable]
    public sealed class UpgradeDefinition
    {
        [SerializeField] private UpgradeId _id;
        [SerializeField] private string _title;
        [SerializeField] private string _description;

        /// <summary>Пустой конструктор нужен сериализации Unity.</summary>
        public UpgradeDefinition()
        {
        }

        /// <summary>Создаёт описание улучшения для встроенного каталога.</summary>
        public UpgradeDefinition(UpgradeId id, string title, string description)
        {
            _id = id;
            _title = title;
            _description = description;
        }

        public UpgradeId Id => _id;

        public string Title => _title;

        public string Description => _description;
    }
}
