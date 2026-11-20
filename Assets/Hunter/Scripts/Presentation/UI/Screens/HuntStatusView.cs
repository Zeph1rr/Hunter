using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>Статусная строка охоты в правом верхнем углу.</summary>
    public sealed class HuntStatusView : MonoBehaviour
    {
        [SerializeField] private Text _text;

        /// <summary>Текст с номером волны и ресурсами.</summary>
        public Text Text => _text;
    }
}
