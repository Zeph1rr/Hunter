namespace Hunter.Core
{
    /// <summary>
    /// Все персонажи игры в порядке показа на экране выбора. Открыт пока только
    /// берсерк: остальные появятся вместе со своими боевыми стилями.
    /// </summary>
    public static class CharacterCatalog
    {
        /// <summary>Персонаж новых забегов и старых сохранений без выбора.</summary>
        public const CharacterId DefaultId = CharacterId.Berserker;

        private const string BerserkerNameKey = "character.berserker.name";
        private const string BerserkerRoleKey = "character.berserker.role";
        private const string SpearHunterNameKey = "character.spear.name";
        private const string SpearHunterRoleKey = "character.spear.role";
        private const string BowHunterNameKey = "character.bow.name";
        private const string BowHunterRoleKey = "character.bow.role";
        private const string ShamanHunterNameKey = "character.shaman.name";
        private const string ShamanHunterRoleKey = "character.shaman.role";

        private static readonly CharacterDefinition[] Definitions =
        {
            new CharacterDefinition(CharacterId.Berserker, BerserkerNameKey, BerserkerRoleKey, true),
            new CharacterDefinition(CharacterId.SpearHunter, SpearHunterNameKey, SpearHunterRoleKey, false),
            new CharacterDefinition(CharacterId.BowHunter, BowHunterNameKey, BowHunterRoleKey, false),
            new CharacterDefinition(CharacterId.ShamanHunter, ShamanHunterNameKey, ShamanHunterRoleKey, false)
        };

        /// <summary>Сколько персонажей показывает экран выбора.</summary>
        public static int Count => Definitions.Length;

        /// <summary>Описание персонажа по порядку показа.</summary>
        public static CharacterDefinition GetAt(int index)
        {
            return Definitions[index];
        }

        /// <summary>Есть ли такой персонаж в каталоге.</summary>
        public static bool IsKnown(CharacterId id)
        {
            for (var index = 0; index < Definitions.Length; index++)
            {
                if (Definitions[index].Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Неизвестный идентификатор (например, из будущего сейва) заменяется берсерком.</summary>
        public static CharacterId Normalize(CharacterId id)
        {
            return IsKnown(id) ? id : DefaultId;
        }
    }
}
