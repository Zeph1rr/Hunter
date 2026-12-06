using Hunter.Core;
using Hunter.Core.Progress;
using Unity.Collections;
using Unity.Entities;

namespace Hunter.Gameplay.Components
{
    /// <summary>
    /// Маркер сущности прогресса забега. Она создаётся в меню, переживает смену сцен
    /// и не удаляется вместе с миром охоты.
    /// </summary>
    public struct RunStateTag : IComponentData
    {
    }

    /// <summary>
    /// Основные данные забега между охотами: имя, слот, ресурсы и счётчик событий костра.
    /// </summary>
    public struct RunProgress : IComponentData
    {
        /// <summary>Имя персонажа в UTF-8, не длиннее 16 символов.</summary>
        public FixedString32Bytes CharacterName;

        /// <summary>Выбранный персонаж забега.</summary>
        public CharacterId CharacterId;

        /// <summary>Номер слота сохранения.</summary>
        public int SlotIndex;

        /// <summary>Номер следующей охоты.</summary>
        public int HuntNumber;

        /// <summary>Припасы — обычный ресурс.</summary>
        public int Supplies;

        /// <summary>Реликвии — редкий ресурс.</summary>
        public int Relics;

        /// <summary>Номер охоты, в которую последний раз строили проект; 0 — ещё не строили.</summary>
        public int LastBuildHuntNumber;

        /// <summary>
        /// Действует дебафф «Позор племени»: следующая охота принесёт вдвое меньше ресурсов.
        /// </summary>
        public bool ShameActive;

        /// <summary>
        /// Забег завершён изгнанием: система сохранения удаляет файл слота.
        /// Флаг снимает система сохранения.
        /// </summary>
        public bool ExpulsionRequested;

        /// <summary>Прогресс изменился и должен быть записан в файл. Флаг снимает система сохранения.</summary>
        public bool SaveRequested;
    }

    /// <summary>Построенные здания забега.</summary>
    public struct RunBuilding : IBufferElementData
    {
        public BuildingId Id;
    }

    /// <summary>Уровень постоянного улучшения Шатра жрицы.</summary>
    public struct RunUpgradeLevelElement : IBufferElementData
    {
        public UpgradeId Id;
        public int Level;
    }

    /// <summary>Счётчики забега для Шатра охотника.</summary>
    public struct RunStatistics : IComponentData
    {
        public int CompletedHunts;
        public int Victories;
        public int Defeats;
        public int BossesKilled;
        public int EnemiesKilled;
        public int RelicsCollected;
    }

    /// <summary>
    /// Состояние сюжетной цепочки вождя: номер текущего задания, засчитанные
    /// победы и цель по победам. Цели по постройкам вычисляются из буфера зданий,
    /// поэтому отдельно не хранятся.
    /// </summary>
    public struct RunQuest : IComponentData
    {
        public int ActiveQuestIndex;
        public int Progress;

        /// <summary>Цель по победам; 0 — текущее задание не требует побед.</summary>
        public int VictoryTarget;
    }

    /// <summary>
    /// Событие Большого костра и временный бафф забега. Событие ждёт ответа,
    /// пока игрок не выберет вариант; бафф действует ограниченное число охот.
    /// </summary>
    public struct RunCampfire : IComponentData
    {
        public int EventIndex;
        public CampfireBuffId BuffId;
        public int BuffHuntsLeft;
    }
}
