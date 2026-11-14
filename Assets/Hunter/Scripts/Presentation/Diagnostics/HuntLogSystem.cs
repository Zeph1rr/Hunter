using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Entities;
using UnityEngine;

namespace Hunter.Presentation.Diagnostics
{
    /// <summary>
    /// Печатает в консоль смену фазы охоты и номера волны.
    /// Только читает ECS и не меняет состояние симуляции.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class HuntLogSystem : SystemBase
    {
        private const string LogPrefix = "[Hunt]";

        private HuntPhase _lastPhase;
        private int _lastWave;
        private bool _initialized;

        protected override void OnUpdate()
        {
            if (!SystemAPI.TryGetSingleton<HuntState>(out var hunt))
            {
                return;
            }

            if (!_initialized)
            {
                _initialized = true;
                _lastPhase = hunt.Phase;
                _lastWave = EffectiveWave(hunt);
                Debug.Log($"{LogPrefix} старт: фаза {hunt.Phase}, волн {hunt.TotalWaves}");
                return;
            }

            if (hunt.Phase != _lastPhase)
            {
                Debug.Log($"{LogPrefix} фаза {_lastPhase} -> {hunt.Phase}, волна {EffectiveWave(hunt)}/{hunt.TotalWaves}");
                _lastPhase = hunt.Phase;
            }

            if (EffectiveWave(hunt) != _lastWave)
            {
                _lastWave = EffectiveWave(hunt);
                Debug.Log($"{LogPrefix} волна {_lastWave}/{hunt.TotalWaves}");
            }
        }

        /// <summary>Номер волны, к которой относится текущее состояние: в выборе улучшения — будущая волна.</summary>
        private static int EffectiveWave(HuntState hunt)
        {
            return hunt.Phase == HuntPhase.UpgradeSelection ? hunt.PendingWaveNumber : hunt.WaveNumber;
        }
    }
}
