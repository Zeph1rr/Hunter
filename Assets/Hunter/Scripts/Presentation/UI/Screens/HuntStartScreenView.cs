using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>Стартовый экран охоты: кнопка старта и отладочная строка выбора волны.</summary>
    public sealed class HuntStartScreenView : MonoBehaviour
    {
        [SerializeField] private HuntButtonView _startButton;
        [SerializeField] private GameObject _debugWaveRow;
        [SerializeField] private Text _debugWaveLabel;
        [SerializeField] private HuntButtonView _debugWaveMinus;
        [SerializeField] private HuntButtonView _debugWavePlus;

        /// <summary>Кнопка «Начать охоту».</summary>
        public HuntButtonView StartButton => _startButton;

        /// <summary>Строка отладочного старта; в релизной сборке выключается.</summary>
        public GameObject DebugWaveRow => _debugWaveRow;

        /// <summary>Подпись отладочной строки.</summary>
        public Text DebugWaveLabel => _debugWaveLabel;

        /// <summary>Кнопка «−» отладочного старта.</summary>
        public HuntButtonView DebugWaveMinus => _debugWaveMinus;

        /// <summary>Кнопка «+» отладочного старта.</summary>
        public HuntButtonView DebugWavePlus => _debugWavePlus;
    }
}
