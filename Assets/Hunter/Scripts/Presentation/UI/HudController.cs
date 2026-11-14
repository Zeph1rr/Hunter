using Hunter.Gameplay.Components;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// HUD здоровья игрока и готовности кулдаун-способности.
    /// Только читает ECS и не меняет состояние симуляции.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class HudController : MonoBehaviour
    {
        private const float EmptyFill = 0f;
        private const float FullFill = 1f;

        private const string HealthTextObjectName = "HealthText";
        private const string HealthFormat = "{0}/{1}";
        private const string FontResourceName = "LegacyRuntime.ttf";
        private const string FallbackFontResourceName = "Arial.ttf";
        private const string MissingFontMessage =
            "HudController: не найден встроенный шрифт UI, текст здоровья не отобразится.";

        private const int HealthFontSize = 20;

        private static readonly Vector2 HealthTextOutlineDistance = new Vector2(1f, -1f);
        private static readonly Color HealthTextOutlineColor = new Color(0f, 0f, 0f, 0.9f);

        [SerializeField] private Image _healthFill;
        [SerializeField] private Image _abilityFill;

        private EntityManager _entityManager;
        private EntityQuery _playerQuery;
        private bool _queryCreated;
        private Entity _playerEntity = Entity.Null;
        private Text _healthText;

        private void Awake()
        {
            // Без спрайта Image типа Filled рисует прямоугольник целиком и игнорирует fillAmount.
            if ((_healthFill != null && _healthFill.sprite == null) ||
                (_abilityFill != null && _abilityFill.sprite == null))
            {
                Debug.LogWarning(
                    "HudController: у полосы не назначен спрайт, fillAmount не будет отображаться.",
                    this);
            }

            CreateHealthText();
        }

        private void OnDestroy()
        {
            // При выходе из Play Mode мир может быть уничтожен раньше HUD.
            if (!_queryCreated)
            {
                return;
            }

            var world = World.DefaultGameObjectInjectionWorld;
            if (world is not { IsCreated: true })
            {
                return;
            }

            _playerQuery.Dispose();
            _queryCreated = false;
        }

        private void Update()
        {
            if (_healthFill == null || _abilityFill == null)
            {
                return;
            }

            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null)
            {
                return;
            }

            _entityManager = world.EntityManager;

            if (!_queryCreated)
            {
                _playerQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>());
                _queryCreated = true;
            }

            if (_playerEntity == Entity.Null || !_entityManager.Exists(_playerEntity))
            {
                if (_playerQuery.IsEmptyIgnoreFilter)
                {
                    return;
                }

                _playerEntity = _playerQuery.GetSingletonEntity();
            }

            var health = _entityManager.GetComponentData<Health>(_playerEntity);
            _healthFill.fillAmount = health.Max > 0f
                ? Mathf.Clamp01(health.Current / health.Max)
                : EmptyFill;
            UpdateHealthText(health);

            var ability = _entityManager.GetComponentData<Ability>(_playerEntity);
            _abilityFill.fillAmount = ability.Cooldown > 0f
                ? FullFill - Mathf.Clamp01(ability.Remaining / ability.Cooldown)
                : FullFill;
        }

        /// <summary>
        /// Создаёт текст поверх полосы здоровья.
        /// uGUI собирается в рантайме, чтобы сцена не зависела от ручной разметки.
        /// </summary>
        private void CreateHealthText()
        {
            if (_healthFill == null || _healthFill.transform.parent is not RectTransform barRect)
            {
                return;
            }

            var font = LoadFont();
            if (font == null)
            {
                return;
            }

            var textObject = new GameObject(HealthTextObjectName, typeof(RectTransform));
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(barRect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = HealthFontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = string.Empty;

            var outline = textObject.AddComponent<Outline>();
            outline.effectColor = HealthTextOutlineColor;
            outline.effectDistance = HealthTextOutlineDistance;

            _healthText = text;
        }

        /// <summary>Показывает текущее и максимальное здоровье в формате current/max.</summary>
        private void UpdateHealthText(in Health health)
        {
            if (_healthText == null)
            {
                return;
            }

            var current = Mathf.Max(0, Mathf.CeilToInt(health.Current));
            var max = Mathf.Max(0, Mathf.CeilToInt(health.Max));
            var value = string.Format(HealthFormat, current, max);

            if (_healthText.text != value)
            {
                _healthText.text = value;
            }
        }

        /// <summary>Встроенный шрифт UI: тот же, что использует HuntScreenSystem.</summary>
        private static Font LoadFont()
        {
            var font = Resources.GetBuiltinResource<Font>(FontResourceName);
            if (font != null)
            {
                return font;
            }

            font = Resources.GetBuiltinResource<Font>(FallbackFontResourceName);
            if (font == null)
            {
                Debug.LogError(MissingFontMessage);
            }

            return font;
        }
    }
}
