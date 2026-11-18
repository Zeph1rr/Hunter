using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// HUD: здоровье игрока, готовность кулдаун-способности и полоса здоровья босса.
    /// Только читает ECS и не меняет состояние симуляции.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class HudController : MonoBehaviour
    {
        private const float EmptyFill = 0f;
        private const float FullFill = 1f;

        private const string HealthTextObjectName = "HealthText";
        private const string BossBarObjectName = "BossHealthBar";
        private const string BossFillObjectName = "Fill";
        private const string BossTextObjectName = "BossHealthText";
        private const string HealthFormat = "{0}/{1}";
        private const string FontResourceName = "LegacyRuntime.ttf";
        private const string FallbackFontResourceName = "Arial.ttf";
        private const string MissingFontMessage =
            "HudController: не найден встроенный шрифт UI, текст здоровья не отобразится.";

        private const int HealthFontSize = 20;
        private const int BossFontSize = 20;

        // Полоса босса: по центру снизу, над нижним краем экрана.
        private const float BossBarWidth = 760f;
        private const float BossBarHeight = 30f;
        private const float BossBarBottomMargin = 56f;
        private const float BossBarPadding = 3f;

        private static readonly Vector2 HealthTextOutlineDistance = new Vector2(1f, -1f);
        private static readonly Color HealthTextOutlineColor = new Color(0f, 0f, 0f, 0.9f);
        private static readonly Color BossBarBackgroundColor = new Color(0.06f, 0.07f, 0.1f, 0.9f);
        private static readonly Color BossBarFillColor = new Color(0.85f, 0.24f, 0.22f, 1f);

        [SerializeField] private Image _healthFill;
        [SerializeField] private Image _abilityFill;

        private EntityManager _entityManager;
        private EntityQuery _playerQuery;
        private EntityQuery _bossQuery;
        private EntityQuery _huntQuery;
        private bool _queriesCreated;
        private Entity _playerEntity = Entity.Null;
        private Text _healthText;

        private GameObject _bossBarRoot;
        private Image _bossFill;
        private Text _bossText;
        private Sprite _whiteSprite;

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
            CreateBossBar();
        }

        private void OnDestroy()
        {
            // При выходе из Play Mode мир может быть уничтожен раньше HUD.
            if (_queriesCreated)
            {
                var world = World.DefaultGameObjectInjectionWorld;
                if (world is { IsCreated: true })
                {
                    _playerQuery.Dispose();
                    _bossQuery.Dispose();
                    _huntQuery.Dispose();
                }

                _queriesCreated = false;
            }

            if (_whiteSprite != null)
            {
                var texture = _whiteSprite.texture;
                Destroy(_whiteSprite);
                if (texture != null)
                {
                    Destroy(texture);
                }
            }
        }

        private void Update()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null)
            {
                return;
            }

            _entityManager = world.EntityManager;
            EnsureQueries();

            UpdatePlayerBars();
            UpdateBossBar();
        }

        private void EnsureQueries()
        {
            if (_queriesCreated)
            {
                return;
            }

            _playerQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>());
            _bossQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<BossTag>(),
                ComponentType.ReadOnly<Health>());
            _huntQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<HuntState>());
            _queriesCreated = true;
        }

        private void UpdatePlayerBars()
        {
            if (_healthFill == null || _abilityFill == null)
            {
                return;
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
        /// Полоса босса внизу по центру: видна только во время боссовой волны,
        /// пока босс жив. Число показывает текущее и максимальное здоровье.
        /// </summary>
        private void UpdateBossBar()
        {
            if (_bossBarRoot == null || _bossFill == null)
            {
                return;
            }

            if (!IsBossBarVisible() || !TryGetBossHealth(out var health))
            {
                SetBossBarVisible(false);
                return;
            }

            SetBossBarVisible(true);
            _bossFill.fillAmount = health.Max > 0f
                ? Mathf.Clamp01(health.Current / health.Max)
                : EmptyFill;
            UpdateBossText(health);
        }

        private bool IsBossBarVisible()
        {
            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return false;
            }

            var huntEntity = _huntQuery.GetSingletonEntity();
            return _entityManager.GetComponentData<HuntState>(huntEntity).Phase == HuntPhase.WaveActive;
        }

        private bool TryGetBossHealth(out Health health)
        {
            health = default;

            if (_bossQuery.IsEmptyIgnoreFilter)
            {
                return false;
            }

            var bosses = _bossQuery.ToEntityArray(Allocator.Temp);
            try
            {
                for (var index = 0; index < bosses.Length; index++)
                {
                    var boss = bosses[index];
                    if (_entityManager.HasComponent<DeadTag>(boss))
                    {
                        continue;
                    }

                    health = _entityManager.GetComponentData<Health>(boss);
                    return true;
                }
            }
            finally
            {
                bosses.Dispose();
            }

            return false;
        }

        private void SetBossBarVisible(bool visible)
        {
            if (_bossBarRoot.activeSelf != visible)
            {
                _bossBarRoot.SetActive(visible);
            }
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

            _healthText = CreateCenteredText(HealthTextObjectName, barRect, HealthFontSize);
        }

        /// <summary>
        /// Собирает полосу босса: фон, заливку и число здоровья.
        /// Спрайт белого прямоугольника создаётся в рантайме, чтобы полоса работала в сборке.
        /// </summary>
        private void CreateBossBar()
        {
            if (transform is not RectTransform canvasRect)
            {
                return;
            }

            _whiteSprite = CreateWhiteSprite();
            if (_whiteSprite == null)
            {
                return;
            }

            var barObject = new GameObject(
                BossBarObjectName,
                typeof(RectTransform),
                typeof(Image));
            var barRect = barObject.GetComponent<RectTransform>();
            barRect.SetParent(canvasRect, false);
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, BossBarBottomMargin);
            barRect.sizeDelta = new Vector2(BossBarWidth, BossBarHeight);

            var background = barObject.GetComponent<Image>();
            background.sprite = _whiteSprite;
            background.color = BossBarBackgroundColor;
            background.raycastTarget = false;

            var fillObject = new GameObject(BossFillObjectName, typeof(RectTransform), typeof(Image));
            var fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.SetParent(barRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(BossBarPadding, BossBarPadding);
            fillRect.offsetMax = new Vector2(-BossBarPadding, -BossBarPadding);

            var fill = fillObject.GetComponent<Image>();
            fill.sprite = _whiteSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.color = BossBarFillColor;
            fill.raycastTarget = false;

            // Ссылка на заливку обязательна: без неё UpdateBossBar считает полосу несобранной
            // и никогда не показывает её.
            _bossFill = fill;

            _bossText = CreateCenteredText(BossTextObjectName, barRect, BossFontSize);
            _bossBarRoot = barObject;
            barObject.SetActive(false);
        }

        /// <summary>Текст по центру прямоугольника с обводкой для читаемости.</summary>
        private static Text CreateCenteredText(string name, RectTransform parent, int fontSize)
        {
            var font = LoadFont();
            if (font == null)
            {
                return null;
            }

            var textObject = new GameObject(name, typeof(RectTransform));
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(parent, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = string.Empty;

            var outline = textObject.AddComponent<Outline>();
            outline.effectColor = HealthTextOutlineColor;
            outline.effectDistance = HealthTextOutlineDistance;

            return text;
        }

        /// <summary>Показывает текущее и максимальное здоровье в формате current/max.</summary>
        private void UpdateHealthText(in Health health)
        {
            if (_healthText == null)
            {
                return;
            }

            var value = FormatHealth(health);
            if (_healthText.text != value)
            {
                _healthText.text = value;
            }
        }

        private void UpdateBossText(in Health health)
        {
            if (_bossText == null)
            {
                return;
            }

            var value = FormatHealth(health);
            if (_bossText.text != value)
            {
                _bossText.text = value;
            }
        }

        private static string FormatHealth(in Health health)
        {
            var current = Mathf.Max(0, Mathf.CeilToInt(health.Current));
            var max = Mathf.Max(0, Mathf.CeilToInt(health.Max));
            return string.Format(HealthFormat, current, max);
        }

        /// <summary>Белый спрайт 4×4 для полос: нужен, чтобы Image типа Filled учитывал fillAmount.</summary>
        private static Sprite CreateWhiteSprite()
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = BossBarObjectName + "Sprite",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[4 * 4];
            for (var index = 0; index < pixels.Length; index++)
            {
                pixels[index] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 4f, 4f),
                new Vector2(0.5f, 0.5f),
                4f,
                0,
                SpriteMeshType.FullRect);
            sprite.name = BossBarObjectName + "Sprite";
            return sprite;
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
