using System;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Правила событий Большого костра: шанс выпадения после охоты, проверка
    /// доступности вариантов и списание ресурсов. Не зависят от ECS и Unity.
    /// </summary>
    public static class CampfireEventRules
    {
        /// <summary>События нет.</summary>
        public const int NoEventIndex = -1;

        /// <summary>Шанс события после охоты, в процентах.</summary>
        public const int EventChancePercent = 30;

        /// <summary>Множитель процентов: 100% — полный шанс.</summary>
        public const int PercentScale = 100;

        /// <summary>Событие может выпасть начиная со второй охоты забега.</summary>
        public const int FirstEventHuntNumber = RunRules.FirstHuntNumber + 1;

        /// <summary>Событие с таким индексом существует.</summary>
        public static bool IsActive(int eventIndex)
        {
            return eventIndex >= 0 && eventIndex < CampfireEventCatalog.All.Count;
        }

        /// <summary>В забеге ждёт ответа событие костра.</summary>
        public static bool IsActive(RunSnapshot snapshot)
        {
            return snapshot != null && IsActive(snapshot.CampfireEventIndex);
        }

        /// <summary>Событие по индексу сохранения; null для «события нет».</summary>
        public static CampfireEventDefinition GetEvent(int eventIndex)
        {
            return IsActive(eventIndex) ? CampfireEventCatalog.All[eventIndex] : null;
        }

        /// <summary>Событие, которое ждёт ответа; null, если костёр спокоен.</summary>
        public static CampfireEventDefinition GetActive(RunSnapshot snapshot)
        {
            return snapshot == null ? null : GetEvent(snapshot.CampfireEventIndex);
        }

        /// <summary>У игрока хватает ресурсов на вариант ответа.</summary>
        public static bool IsOptionAvailable(RunSnapshot snapshot, CampfireEventOption option)
        {
            if (snapshot == null || option == null)
            {
                return false;
            }

            return snapshot.Supplies + option.SuppliesDelta >= 0 &&
                   snapshot.Relics + option.RelicsDelta >= 0;
        }

        /// <summary>Применяет приращение ресурса, не опуская его ниже нуля.</summary>
        public static int ApplyDelta(int value, int delta)
        {
            return Math.Max(0, value + delta);
        }

        /// <summary>
        /// Разыгрывает событие после охоты. Событие не выпадает после первой охоты,
        /// а также пока предыдущее событие ждёт ответа.
        /// </summary>
        public static bool TryStartEvent(
            int completedHuntNumber,
            float chanceRoll01,
            float eventRoll01,
            out int eventIndex)
        {
            eventIndex = NoEventIndex;

            if (completedHuntNumber < FirstEventHuntNumber)
            {
                return false;
            }

            if (chanceRoll01 * PercentScale >= EventChancePercent)
            {
                return false;
            }

            eventIndex = SelectEvent(eventRoll01);
            return true;
        }

        /// <summary>Выбирает событие по броску от 0 до 1; крайние значения безопасны.</summary>
        public static int SelectEvent(float roll01)
        {
            var count = CampfireEventCatalog.All.Count;
            var index = (int)(roll01 * count);

            if (index < 0)
            {
                return 0;
            }

            return index >= count ? count - 1 : index;
        }

        /// <summary>
        /// Завершает охоту для костра: уменьшает срок баффа и, если событие не ждёт
        /// ответа, разыгрывает новое. Вызывается один раз за охоту.
        /// </summary>
        public static void AdvanceAfterHunt(
            int completedHuntNumber,
            float chanceRoll01,
            float eventRoll01,
            ref int activeEventIndex,
            ref CampfireBuffId buffId,
            ref int buffHuntsLeft)
        {
            if (buffHuntsLeft > 0)
            {
                buffHuntsLeft -= 1;
                if (buffHuntsLeft <= 0)
                {
                    buffHuntsLeft = 0;
                    buffId = CampfireBuffId.None;
                }
            }

            if (IsActive(activeEventIndex))
            {
                return;
            }

            if (TryStartEvent(completedHuntNumber, chanceRoll01, eventRoll01, out var rolledEvent))
            {
                activeEventIndex = rolledEvent;
            }
        }
    }
}
