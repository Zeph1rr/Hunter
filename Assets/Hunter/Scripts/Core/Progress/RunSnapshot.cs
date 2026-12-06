using System;
using System.Collections.Generic;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Уровень постоянного улучшения из Шатра жрицы.
    /// </summary>
    [Serializable]
    public struct RunUpgradeLevel
    {
        /// <summary>Идентификатор улучшения из UpgradeCatalog.</summary>
        public int UpgradeId;

        /// <summary>Сколько раз улучшение куплено.</summary>
        public int Level;
    }

    /// <summary>
    /// Полное состояние забега между охотами. Именно эти поля пишутся в бинарный сейв,
    /// поэтому состав и порядок данных не зависят от ECS-компонентов.
    /// </summary>
    [Serializable]
    public sealed class RunSnapshot
    {
        /// <summary>Отображаемое имя персонажа, 1–16 символов.</summary>
        public string CharacterName = string.Empty;

        /// <summary>Выбранный персонаж; старые сохранения читаются как берсерк.</summary>
        public CharacterId CharacterId = CharacterCatalog.DefaultId;

        /// <summary>Номер слота сохранения, 0…<see cref="RunRules.SlotCount"/> − 1.</summary>
        public int SlotIndex;

        /// <summary>Номер следующей охоты; первая охота забега — 1.</summary>
        public int HuntNumber = RunRules.FirstHuntNumber;

        /// <summary>Припасы — обычный ресурс.</summary>
        public int Supplies;

        /// <summary>Реликвии — редкий ресурс.</summary>
        public int Relics;

        /// <summary>Событие костра, ожидающее ответа; −1 — события нет.</summary>
        public int CampfireEventIndex = CampfireEventRules.NoEventIndex;

        /// <summary>Активный временный бафф костра.</summary>
        public CampfireBuffId CampfireBuffId = CampfireBuffId.None;

        /// <summary>Сколько охот осталось действовать баффу.</summary>
        public int CampfireBuffHuntsLeft;

        /// <summary>Номер охоты, в которую последний раз строили проект; 0 — ещё не строили.</summary>
        public int LastBuildHuntNumber = TribeBuildingRules.NoBuildHuntNumber;

        /// <summary>Действует дебафф «Позор племени» до конца следующей охоты.</summary>
        public bool ShameActive;

        /// <summary>Построенные здания забега.</summary>
        public List<BuildingId> Buildings = new List<BuildingId>();

        /// <summary>Постоянные улучшения Шатра жрицы.</summary>
        public List<RunUpgradeLevel> Upgrades = new List<RunUpgradeLevel>();

        /// <summary>Сколько охот завершено любым исходом.</summary>
        public int CompletedHunts;

        /// <summary>Сколько охот выиграно.</summary>
        public int Victories;

        /// <summary>Сколько охот проиграно.</summary>
        public int Defeats;

        /// <summary>Сколько боссов убито.</summary>
        public int BossesKilled;

        /// <summary>Сколько врагов убито за все охоты, включая боссов.</summary>
        public int EnemiesKilled;

        /// <summary>Сколько Реликвий собрано за все охоты.</summary>
        public int RelicsCollected;

        /// <summary>Номер текущего задания вождя; равен числу заданий, когда цепочка пройдена.</summary>
        public int ActiveQuestIndex = TribeQuestRules.FirstQuestIndex;

        /// <summary>Победы, засчитанные текущему заданию вождя.</summary>
        public int QuestProgress;

        /// <summary>Момент последнего сохранения в UTC-тиках.</summary>
        public long SavedAtUtcTicks;

        /// <summary>Новый забег: имя, свободный слот и стартовые значения.</summary>
        public static RunSnapshot CreateNew(
            string characterName,
            int slotIndex,
            CharacterId characterId = CharacterCatalog.DefaultId)
        {
            return new RunSnapshot
            {
                CharacterName = CharacterNameRules.Normalize(characterName),
                CharacterId = CharacterCatalog.Normalize(characterId),
                SlotIndex = slotIndex,
                HuntNumber = RunRules.FirstHuntNumber
            };
        }

        /// <summary>Копия момента сохранения с текущим временем.</summary>
        public RunSnapshot CloneForSave()
        {
            return new RunSnapshot
            {
                CharacterName = CharacterName,
                CharacterId = CharacterId,
                SlotIndex = SlotIndex,
                HuntNumber = HuntNumber,
                Supplies = Supplies,
                Relics = Relics,
                CampfireEventIndex = CampfireEventIndex,
                CampfireBuffId = CampfireBuffId,
                CampfireBuffHuntsLeft = CampfireBuffHuntsLeft,
                LastBuildHuntNumber = LastBuildHuntNumber,
                ShameActive = ShameActive,
                Buildings = new List<BuildingId>(Buildings),
                Upgrades = new List<RunUpgradeLevel>(Upgrades),
                CompletedHunts = CompletedHunts,
                Victories = Victories,
                Defeats = Defeats,
                BossesKilled = BossesKilled,
                EnemiesKilled = EnemiesKilled,
                RelicsCollected = RelicsCollected,
                ActiveQuestIndex = ActiveQuestIndex,
                QuestProgress = QuestProgress,
                SavedAtUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        /// <summary>Время последнего сохранения; невалидные тики дают DateTime.MinValue.</summary>
        public DateTime SavedAtUtc
        {
            get
            {
                if (SavedAtUtcTicks <= 0 || SavedAtUtcTicks > DateTime.MaxValue.Ticks)
                {
                    return DateTime.MinValue;
                }

                return new DateTime(SavedAtUtcTicks, DateTimeKind.Utc);
            }
        }
    }
}
