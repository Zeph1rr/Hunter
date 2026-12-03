namespace Hunter.Core.Progress
{
    /// <summary>
    /// Правила Шатра вождя: когда открывается сам шатёр, какие проекты доступны
    /// и сколько они стоят. За одну охоту разрешено построить только один проект.
    /// </summary>
    public static class TribeBuildingRules
    {
        /// <summary>Сколько завершённых охот открывает Шатёр вождя.</summary>
        public const int ChiefTentCompletedHunts = 2;

        /// <summary>Сколько побед нужно, чтобы вождь предложил Шатёр жрицы.</summary>
        public const int PriestessRequiredVictories = 1;

        /// <summary>Сколько побед нужно, чтобы вождь предложил Шатёр шамана.</summary>
        public const int ShamanRequiredVictories = 2;

        /// <summary>Сколько побед нужно, чтобы вождь предложил Псарни.</summary>
        public const int KennelsRequiredVictories = 3;

        /// <summary>Значение «строительство ещё ни разу не велось».</summary>
        public const int NoBuildHuntNumber = 0;

        private const int PriestessSuppliesCost = 90;
        private const int PriestessRelicsCost = 4;
        private const int ShamanSuppliesCost = 120;
        private const int ShamanRelicsCost = 5;
        private const int KennelsSuppliesCost = 150;
        private const int KennelsRelicsCost = 6;

        /// <summary>Проекты, которые строятся за ресурсы, в порядке открытия.</summary>
        public static readonly BuildingId[] ProjectOrder =
        {
            BuildingId.PriestessTent,
            BuildingId.ShamanTent,
            BuildingId.Kennels
        };

        /// <summary>Шатёр вождя открыт после двух завершённых охот любого исхода.</summary>
        public static bool IsChiefTentUnlocked(RunSnapshot snapshot)
        {
            return snapshot != null && snapshot.CompletedHunts >= ChiefTentCompletedHunts;
        }

        /// <summary>Проект строится за ресурсы, а не стоит в поселении с самого начала.</summary>
        public static bool IsProject(BuildingId id)
        {
            return GetRequiredVictories(id) > 0;
        }

        /// <summary>Сколько побед нужно для проекта; 0 — это не проект вождя.</summary>
        public static int GetRequiredVictories(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.PriestessTent:
                    return PriestessRequiredVictories;
                case BuildingId.ShamanTent:
                    return ShamanRequiredVictories;
                case BuildingId.Kennels:
                    return KennelsRequiredVictories;
                default:
                    return 0;
            }
        }

        /// <summary>Здание уже стоит в поселении этого забега.</summary>
        public static bool IsBuilt(RunSnapshot snapshot, BuildingId id)
        {
            if (snapshot == null)
            {
                return false;
            }

            for (var index = 0; index < snapshot.Buildings.Count; index++)
            {
                if (snapshot.Buildings[index] == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Вождь готов предложить проект: победы набраны, здание ещё не построено.</summary>
        public static bool IsProjectAvailable(RunSnapshot snapshot, BuildingId id)
        {
            return snapshot != null &&
                   IsProject(id) &&
                   snapshot.Victories >= GetRequiredVictories(id) &&
                   !IsBuilt(snapshot, id);
        }

        /// <summary>
        /// В эту охоту ещё ничего не строили. Номер охоты растёт после каждой охоты,
        /// поэтому один проект строится между двумя охотами.
        /// </summary>
        public static bool CanBuildThisHunt(RunSnapshot snapshot)
        {
            return snapshot != null && snapshot.LastBuildHuntNumber < snapshot.HuntNumber;
        }

        /// <summary>Стоимость проекта; false для здания, которое не строит вождь.</summary>
        public static bool TryGetCost(BuildingId id, out int supplies, out int relics)
        {
            switch (id)
            {
                case BuildingId.PriestessTent:
                    supplies = PriestessSuppliesCost;
                    relics = PriestessRelicsCost;
                    return true;

                case BuildingId.ShamanTent:
                    supplies = ShamanSuppliesCost;
                    relics = ShamanRelicsCost;
                    return true;

                case BuildingId.Kennels:
                    supplies = KennelsSuppliesCost;
                    relics = KennelsRelicsCost;
                    return true;

                default:
                    supplies = 0;
                    relics = 0;
                    return false;
            }
        }
    }
}
