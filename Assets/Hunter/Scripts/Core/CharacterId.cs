namespace Hunter.Core
{
    /// <summary>
    /// Игровые персонажи. Значения пишутся в файл сохранения, поэтому
    /// существующие номера менять нельзя — новые персонажи добавляются в конец.
    /// </summary>
    public enum CharacterId
    {
        /// <summary>Берсерк — первый и пока единственный доступный персонаж.</summary>
        Berserker = 0,

        /// <summary>Охотник с копьём.</summary>
        SpearHunter = 1,

        /// <summary>Охотник с луком.</summary>
        BowHunter = 2,

        /// <summary>Шаман-охотник.</summary>
        ShamanHunter = 3
    }
}
