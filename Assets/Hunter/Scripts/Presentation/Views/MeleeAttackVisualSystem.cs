using System.Collections.Generic;
using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hunter.Presentation.Views
{
    /// <summary>
    /// Показывает коллайдер ближнего удара: круг того же радиуса, по которому боевая система
    /// решала, кто попал под удар. Это игровой фидбек, поэтому слой работает и в релизной сборке,
    /// в отличие от отладочных кругов радиусов.
    /// Только читает ECS и не меняет состояние симуляции.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class MeleeAttackVisualSystem : SystemBase
    {
        private const string RootObjectName = "MeleeAttackVisuals";
        private const string DiscObjectName = "MeleeAttackDisc";
        private const string DiscTextureName = "MeleeAttackDiscTexture";
        private const string DiscSpriteName = "MeleeAttackDiscSprite";
        private const string DefaultSpriteShaderName = "Sprites/Default";
        private const string LitSpriteShaderName = "Universal Render Pipeline/2D/Sprite-Lit-Default";

        private const int DiscTextureSize = 128;

        /// <summary>Между землёй (-100) и сущностями (0): круг читается, но не закрывает бойцов.</summary>
        private const int DiscSortingOrder = -1;
        private const float DiscDiameterScale = 2f;
        private const float OuterRadiusPixels = DiscTextureSize * 0.5f - 1f;
        private const float InnerFadeStart = 0.82f;
        private const float FillAlpha = 0.16f;
        private const float RimAlpha = 0.65f;
        private const float MinScale = 0.01f;

        private static readonly Color PlayerColor = new Color(1f, 0.78f, 0.3f, 1f);
        private static readonly Color EnemyColor = new Color(1f, 0.28f, 0.24f, 1f);

        /// <summary>Один живой круг: время жизни, длительность и базовый цвет.</summary>
        private sealed class Disc
        {
            public GameObject Instance;
            public SpriteRenderer Renderer;
            public float Remaining;
            public float Duration;
            public Color Color;
        }

        private readonly List<Disc> _active = new();
        private readonly Stack<Disc> _pool = new();

        private EntityQuery _effectsQuery;
        private Transform _root;
        private Sprite _discSprite;
        private Material _material;
        private bool _initialized;

        protected override void OnCreate()
        {
            _effectsQuery = GetEntityQuery(ComponentType.ReadWrite<MeleeAttackEffects>());
        }

        protected override void OnDestroy()
        {
            ReleaseResources();
        }

        protected override void OnUpdate()
        {
            EnsureInitialized();
            UpdateActiveDiscs();

            if (!_initialized)
            {
                return;
            }

            ConsumeEffects();
        }

        /// <summary>Создаёт корень, спрайт и материал один раз.</summary>
        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            var rootObject = new GameObject(RootObjectName);
            _root = rootObject.transform;
            _discSprite = CreateDiscSprite();
            _material = CreateMaterial();
            _initialized = _root != null && _discSprite != null;
        }

        /// <summary>Забирает события ударов и запускает для каждого круг.</summary>
        private void ConsumeEffects()
        {
            if (_effectsQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var entities = _effectsQuery.ToEntityArray(Allocator.Temp);
            try
            {
                for (var index = 0; index < entities.Length; index++)
                {
                    // Буфер нужен на запись: после показа событий он очищается.
                    var effects = EntityManager.GetBuffer<MeleeAttackEffects>(entities[index]);
                    for (var effectIndex = 0; effectIndex < effects.Length; effectIndex++)
                    {
                        var effect = effects[effectIndex];
                        Show(effect);
                    }

                    effects.Clear();
                }
            }
            finally
            {
                entities.Dispose();
            }
        }

        private void Show(in MeleeAttackEffects effect)
        {
            if (effect.Radius < MeleeEffectDefaults.MinRadius)
            {
                return;
            }

            var disc = AcquireDisc();
            if (disc == null)
            {
                return;
            }

            disc.Instance.transform.position = new Vector3(effect.Position.x, effect.Position.y, 0f);
            var diameter = effect.Radius * DiscDiameterScale;
            disc.Instance.transform.localScale = new Vector3(diameter, diameter, 1f);
            disc.Color = effect.Owner == MeleeEffectOwner.Player ? PlayerColor : EnemyColor;
            disc.Duration = MeleeEffectDefaults.Duration;
            disc.Remaining = MeleeEffectDefaults.Duration;
            disc.Instance.SetActive(true);
            ApplyColor(disc);
        }

        /// <summary>Гасит и возвращает в пул отработавшие круги.</summary>
        private void UpdateActiveDiscs()
        {
            var deltaTime = World.Time.DeltaTime;

            for (var index = _active.Count - 1; index >= 0; index--)
            {
                var disc = _active[index];
                disc.Remaining -= deltaTime;

                if (disc.Remaining <= 0f)
                {
                    disc.Instance.SetActive(false);
                    _active.RemoveAt(index);
                    _pool.Push(disc);
                    continue;
                }

                ApplyColor(disc);
            }
        }

        /// <summary>Прозрачность падает вместе с остатком времени: удар гаснет плавно.</summary>
        private static void ApplyColor(Disc disc)
        {
            var fade = disc.Duration > 0f ? Mathf.Clamp01(disc.Remaining / disc.Duration) : 0f;
            disc.Renderer.color = new Color(disc.Color.r, disc.Color.g, disc.Color.b, fade);
        }

        private Disc AcquireDisc()
        {
            if (_pool.Count > 0)
            {
                var pooled = _pool.Pop();
                _active.Add(pooled);
                return pooled;
            }

            if (_root == null || _discSprite == null)
            {
                return null;
            }

            var discObject = new GameObject(DiscObjectName, typeof(SpriteRenderer));
            discObject.transform.SetParent(_root, false);

            var spriteRenderer = discObject.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = _discSprite;
            spriteRenderer.sortingOrder = DiscSortingOrder;

            if (_material != null)
            {
                spriteRenderer.sharedMaterial = _material;
            }

            var disc = new Disc
            {
                Instance = discObject,
                Renderer = spriteRenderer,
                Remaining = 0f,
                Duration = MeleeEffectDefaults.Duration,
                Color = Color.white
            };

            _active.Add(disc);
            return disc;
        }

        /// <summary>Заливка с ярким краем: видно и площадь удара, и её границу.</summary>
        private static Sprite CreateDiscSprite()
        {
            var texture = new Texture2D(DiscTextureSize, DiscTextureSize, TextureFormat.RGBA32, false)
            {
                name = DiscTextureName,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[DiscTextureSize * DiscTextureSize];
            var center = (DiscTextureSize - 1) * 0.5f;
            var rimWidth = 1f - InnerFadeStart;

            for (var y = 0; y < DiscTextureSize; y++)
            {
                for (var x = 0; x < DiscTextureSize; x++)
                {
                    var offsetX = x - center;
                    var offsetY = y - center;
                    var distance = Mathf.Sqrt(offsetX * offsetX + offsetY * offsetY);
                    var normalized = distance / OuterRadiusPixels;

                    var fill = 1f - Mathf.Clamp01(normalized / InnerFadeStart);
                    var rim = Mathf.Clamp01((normalized - InnerFadeStart) / rimWidth);
                    var edgeFade = Mathf.Clamp01((1f - normalized) * OuterRadiusPixels);
                    var alpha = Mathf.Clamp01(FillAlpha * fill + RimAlpha * rim) * edgeFade;

                    pixels[y * DiscTextureSize + x] =
                        new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, DiscTextureSize, DiscTextureSize),
                new Vector2(0.5f, 0.5f),
                DiscTextureSize,
                0,
                SpriteMeshType.FullRect);
            sprite.name = DiscSpriteName;
            return sprite;
        }

        /// <summary>
        /// Материал спрайтов сцены. Сначала берётся неподсвечиваемый Sprites/Default:
        /// в сцене нет Light2D, поэтому Lit-материал дал бы чёрные круги.
        /// </summary>
        private static Material CreateMaterial()
        {
            var shader = Shader.Find(DefaultSpriteShaderName);
            if (shader == null)
            {
                shader = Shader.Find(LitSpriteShaderName);
            }

            return shader != null ? new Material(shader) : null;
        }

        private void ReleaseResources()
        {
            for (var index = 0; index < _active.Count; index++)
            {
                if (_active[index].Instance != null)
                {
                    Object.Destroy(_active[index].Instance);
                }
            }

            while (_pool.Count > 0)
            {
                var pooled = _pool.Pop();
                if (pooled.Instance != null)
                {
                    Object.Destroy(pooled.Instance);
                }
            }

            _active.Clear();

            if (_material != null)
            {
                Object.Destroy(_material);
            }

            if (_discSprite != null)
            {
                var texture = _discSprite.texture;
                Object.Destroy(_discSprite);
                if (texture != null)
                {
                    Object.Destroy(texture);
                }
            }

            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
            }

            _initialized = false;
        }
    }
}
