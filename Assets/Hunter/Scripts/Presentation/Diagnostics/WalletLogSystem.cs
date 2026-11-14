using Hunter.Gameplay.Components;
using Unity.Entities;
using UnityEngine;

namespace Hunter.Presentation.Diagnostics
{
    /// <summary>
    /// Печатает в консоль каждое изменение кошелька ресурсов: было, стало, прибавка.
    /// Только читает ECS и не меняет состояние симуляции.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class WalletLogSystem : SystemBase
    {
        private const string LogPrefix = "[Wallet]";
        private const string DiffFormat = "+#;-#;0";

        private EntityQuery _walletQuery;
        private int _lastValue;
        private bool _initialized;

        protected override void OnCreate()
        {
            _walletQuery = GetEntityQuery(ComponentType.ReadOnly<ResourceWallet>());
        }

        protected override void OnUpdate()
        {
            if (_walletQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var currentValue = _walletQuery.GetSingleton<ResourceWallet>().Value;

            // Первое значение запоминаем без вывода: это стартовый баланс, а не изменение.
            if (!_initialized)
            {
                _initialized = true;
                _lastValue = currentValue;
                return;
            }

            if (currentValue == _lastValue)
            {
                return;
            }

            var diff = currentValue - _lastValue;
            Debug.Log($"{LogPrefix} {_lastValue} -> {currentValue} ({diff.ToString(DiffFormat)})");
            _lastValue = currentValue;
        }
    }
}
