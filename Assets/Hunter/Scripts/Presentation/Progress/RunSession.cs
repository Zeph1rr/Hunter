using System;
using Hunter.Core;
using Hunter.Core.Progress;
using Hunter.Gameplay.Bootstrap;
using Unity.Entities;

namespace Hunter.Presentation.Progress
{
    /// <summary>
    /// Связывает окна меню с прогрессом забега: создаёт и загружает ECS-сущность,
    /// а файлы читает и пишет через <see cref="RunSaveStorage"/>.
    /// </summary>
    public static class RunSession
    {
        /// <summary>Хранилище сохранений игры.</summary>
        public static RunSaveStorage Storage => RunSaveStorage.Default;

        /// <summary>Есть хотя бы один целый слот для кнопки «Загрузить игру».</summary>
        public static bool HasLoadableSave()
        {
            var slots = Storage.ReadSlots();
            for (var index = 0; index < slots.Length; index++)
            {
                if (slots[index].IsLoadable)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Четыре карточки окна загрузки.</summary>
        public static RunSaveSlot[] ReadSlots()
        {
            return Storage.ReadSlots();
        }

        /// <summary>Первый свободный слот или −1, если все четыре заняты.</summary>
        public static int FindFreeSlot()
        {
            return Storage.FindFreeSlot();
        }

        /// <summary>Занято ли имя персонажа другим сохранением.</summary>
        public static bool IsNameTaken(string characterName)
        {
            return Storage.IsNameTaken(characterName);
        }

        /// <summary>
        /// Создаёт новый забег в указанном слоте и сразу пишет файл. Прежний забег этого
        /// слота заменяется осознанно: окно имени спрашивает подтверждение, когда слотов нет.
        /// </summary>
        public static bool StartNewRun(string characterName, CharacterId characterId, int slotIndex)
        {
            var normalized = CharacterNameRules.Normalize(characterName);
            if (!CharacterNameRules.IsValid(normalized) || IsNameTaken(normalized))
            {
                return false;
            }

            var snapshot = RunSnapshot.CreateNew(normalized, slotIndex, characterId);
            if (!Storage.ReplaceSlot(slotIndex, snapshot))
            {
                return false;
            }

            return ApplySnapshot(snapshot);
        }

        /// <summary>Загружает забег из слота в ECS. Файл остаётся на месте.</summary>
        public static bool TryLoadRun(int slotIndex, out RunSnapshot snapshot)
        {
            if (!Storage.TryLoad(slotIndex, out snapshot))
            {
                return false;
            }

            return ApplySnapshot(snapshot);
        }

        /// <summary>
        /// Пишет текущий прогресс из ECS в файл слота. Используется Воротами в скале
        /// и любым действием хаба, которое не должно терять изменения.
        /// </summary>
        public static bool TrySaveCurrentRun()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                return false;
            }

            var snapshot = RunStateFactory.CreateSnapshot(world.EntityManager);
            return snapshot != null && Storage.Save(snapshot);
        }

        /// <summary>Создаёт ECS-сущность прогресса по снимку; false, если мир ещё не создан.</summary>
        private static bool ApplySnapshot(RunSnapshot snapshot)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null)
            {
                return false;
            }

            RunStateFactory.Replace(world.EntityManager, snapshot);
            return true;
        }
    }
}
