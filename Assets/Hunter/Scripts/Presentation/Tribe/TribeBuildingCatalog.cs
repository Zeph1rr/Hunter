using Hunter.Core.Progress;

namespace Hunter.Presentation.Tribe
{
    /// <summary>Что делает основная кнопка карточки здания.</summary>
    public enum TribeBuildingAction
    {
        /// <summary>Действия нет: карточка только показывает сведения.</summary>
        None = 0,

        /// <summary>Начать следующую охоту.</summary>
        Hunt = 1,

        /// <summary>Сохранить забег и выйти в главное меню.</summary>
        SaveAndExit = 2
    }

    /// <summary>
    /// Подписи и действия зданий Племени. Тексты хранятся только в translations.json,
    /// поэтому здесь лежат ключи, а не готовые строки.
    /// </summary>
    public static class TribeBuildingCatalog
    {
        /// <summary>Здания, которые стоят в поселении с первого визита.</summary>
        public static readonly BuildingId[] StartingBuildings =
        {
            BuildingId.VillageGate,
            BuildingId.RockGate,
            BuildingId.GreatCampfire,
            BuildingId.HunterTent
        };

        /// <summary>Здания, которые игрок строит через Шатёр вождя.</summary>
        public static readonly BuildingId[] ProjectBuildings =
        {
            BuildingId.ChiefTent,
            BuildingId.PriestessTent,
            BuildingId.ShamanTent,
            BuildingId.Kennels
        };

        /// <summary>Ключ названия здания; пустая строка для неизвестного идентификатора.</summary>
        public static string GetTitleKey(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.VillageGate:
                    return "tribe.building.village_gate";
                case BuildingId.RockGate:
                    return "tribe.building.rock_gate";
                case BuildingId.GreatCampfire:
                    return "tribe.building.great_campfire";
                case BuildingId.HunterTent:
                    return "tribe.building.hunter_tent";
                case BuildingId.ChiefTent:
                    return "tribe.building.chief_tent";
                case BuildingId.PriestessTent:
                    return "tribe.building.priestess_tent";
                case BuildingId.ShamanTent:
                    return "tribe.building.shaman_tent";
                case BuildingId.Kennels:
                    return "tribe.building.kennels";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Ключ описания здания; пустая строка для неизвестного идентификатора.</summary>
        public static string GetDescriptionKey(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.VillageGate:
                    return "tribe.building.village_gate.description";
                case BuildingId.RockGate:
                    return "tribe.building.rock_gate.description";
                case BuildingId.GreatCampfire:
                    return "tribe.building.great_campfire.description";
                case BuildingId.HunterTent:
                    return "tribe.building.hunter_tent.description";
                case BuildingId.ChiefTent:
                    return "tribe.building.chief_tent.description";
                case BuildingId.PriestessTent:
                    return "tribe.building.priestess_tent.description";
                case BuildingId.ShamanTent:
                    return "tribe.building.shaman_tent.description";
                case BuildingId.Kennels:
                    return "tribe.building.kennels.description";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Действие основной кнопки карточки.</summary>
        public static TribeBuildingAction GetAction(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.VillageGate:
                    return TribeBuildingAction.Hunt;
                case BuildingId.RockGate:
                    return TribeBuildingAction.SaveAndExit;
                default:
                    return TribeBuildingAction.None;
            }
        }
    }
}
