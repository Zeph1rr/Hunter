using System;
using UnityEngine;

namespace Hunter.Core
{
    /// <summary>
    /// Описание персонажа для экрана выбора: подписи и доступность.
    /// Боевые параметры пока зашиты в берсерка, остальные персонажи закрыты.
    /// </summary>
    [Serializable]
    public sealed class CharacterDefinition
    {
        [SerializeField] private CharacterId _id;
        [SerializeField] private string _nameKey;
        [SerializeField] private string _roleKey;
        [SerializeField] private bool _isAvailable;

        /// <summary>Создаёт описание персонажа. Используется встроенным каталогом.</summary>
        public CharacterDefinition(CharacterId id, string nameKey, string roleKey, bool isAvailable)
        {
            _id = id;
            _nameKey = nameKey;
            _roleKey = roleKey;
            _isAvailable = isAvailable;
        }

        /// <summary>Идентификатор персонажа.</summary>
        public CharacterId Id => _id;

        /// <summary>Ключ названия в файле переводов.</summary>
        public string NameKey => _nameKey;

        /// <summary>Ключ короткого описания роли в файле переводов.</summary>
        public string RoleKey => _roleKey;

        /// <summary>Можно ли выбрать персонажа в новой игре.</summary>
        public bool IsAvailable => _isAvailable;
    }
}
