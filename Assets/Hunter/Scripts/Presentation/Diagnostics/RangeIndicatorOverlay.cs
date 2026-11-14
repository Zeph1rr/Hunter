using System.Collections.Generic;
using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hunter.Presentation.Diagnostics
{
    /// <summary>
    /// Отладочный слой периода разработки: рисует круги дистанции атаки,
    /// радиуса способности и радиусов столкновений прямо в мире.
    /// Круги повторяют фактические проверки систем, поэтому по ним видно,
    /// с какого расстояния враг достаёт игрока.
    /// Работает только в редакторе и development-сборках; F1 скрывает и показывает слой.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class RangeIndicatorOverlay : MonoBehaviour
    {
        private const string RootObjectName = "RangeIndicators";
        private const string RingObjectName = "RangeRing";
        private const string RingSpriteName = "RangeRingSprite";
        private const string SpriteLitShaderName = "Universal Render Pipeline/2D/Sprite-Lit-Default";
        private const string SpriteDefaultShaderName = "Sprites/Default";

        private const int RingTextureSize = 128;
        private const float RingThicknessPixels = 3f;
        private const int RingSortingOrder = -10;
        private const float RingDiameterScale = 2f;
        private const float MinRingRadius = 0.05f;

        private const Key ToggleKey = Key.F1;

        private static readonly Color PlayerAttackColor = new Color(1f, 0.72f, 0.25f, 0.5f);
        private static readonly Color PlayerAbilityColor = new Color(0.35f, 0.9f, 1f, 0.4f);
        private static readonly Color PlayerCollisionColor = new Color(1f, 1f, 1f, 0.28f);
        private static readonly Color EnemyMeleeColor = new Color(1f, 0.35f, 0.3f, 0.45f);
        private static readonly Color EnemyRangedColor = new Color(1f, 0.62f, 0.25f, 0.4f);
        private static readonly Color EnemySprinterColor = new Color(0.55f, 0.75f, 1f, 0.45f);
        private static readonly Color EnemyBossColor = new Color(1f, 0.15f, 0.15f, 0.6f);
        private static readonly Color EnemyCollisionColor = new Color(1f, 1f, 1f, 0.16f);

        [SerializeField] private bool _showPlayerRadii = true;
        [SerializeField] private bool _showEnemyRadii = true;
        [SerializeField] private bool _showCollisionRadii = true;

        private readonly List<SpriteRenderer> _rings = new();

        private EntityManager _entityManager;
        private EntityQuery _playerQuery;
        private EntityQuery _enemyQuery;
        private bool _queriesCreated;
        private Transform _root;
        private Sprite _ringSprite;
        private Material _ringMaterial;
        private int _ringsUsed;
        private bool _visible = true;

        private void Awake()
        {
            var rootObject = new GameObject(RootObjectName);
            _root = rootObject.transform;
            _root.SetParent(transform, false);

            _ringSprite = CreateRingSprite();
            _ringMaterial = CreateRingMaterial();
        }

        private void OnDestroy()
        {
            // При выходе из Play Mode мир может быть уничтожен раньше представления.
            if (_queriesCreated)
            {
                var world = World.DefaultGameObjectInjectionWorld;
                if (world is { IsCreated: true })
                {
                    _playerQuery.Dispose();
                    _enemyQuery.Dispose();
                }

                _queriesCreated = false;
            }

            if (_ringMaterial != null)
            {
                Destroy(_ringMaterial);
            }

            if (_ringSprite != null)
            {
                var texture = _ringSprite.texture;
                Destroy(_ringSprite);
                if (texture != null)
                {
                    Destroy(texture);
                }
            }

            if (_root != null)
            {
                Destroy(_root.gameObject);
            }
        }

        private void Update()
        {
            HandleToggle();

            if (!_visible)
            {
                HideAllRings();
                return;
            }

            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                HideAllRings();
                return;
            }

            _entityManager = world.EntityManager;
            EnsureQueries();

            _ringsUsed = 0;

            var hasPlayer = TryGetPlayer(out var player, out var playerPosition, out var playerRadius);

            if (hasPlayer && _showPlayerRadii)
            {
                DrawPlayerRings(player, playerPosition);
            }

            if (_showEnemyRadii)
            {
                DrawEnemyRings(playerRadius);
            }

            HideUnusedRings();
        }

        private void EnsureQueries()
        {
            if (_queriesCreated)
            {
                return;
            }

            _playerQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<PlayerTag>(),
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<AttackStats>(),
                ComponentType.ReadOnly<Ability>(),
                ComponentType.ReadOnly<CollisionRadius>());

            _enemyQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<EnemyTag>(),
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<AttackStats>(),
                ComponentType.ReadOnly<CollisionRadius>(),
                ComponentType.ReadOnly<EnemyAi>());

            _queriesCreated = true;
        }

        private bool TryGetPlayer(out Entity player, out float2 position, out float radius)
        {
            player = Entity.Null;
            position = float2.zero;
            radius = 0f;

            var players = _playerQuery.ToEntityArray(Allocator.Temp);
            try
            {
                for (var index = 0; index < players.Length; index++)
                {
                    var entity = players[index];
                    if (_entityManager.HasComponent<DeadTag>(entity))
                    {
                        continue;
                    }

                    player = entity;
                    position = _entityManager.GetComponentData<LocalTransform>(entity).Position.xy;
                    radius = _entityManager.GetComponentData<CollisionRadius>(entity).Value;
                    return true;
                }
            }
            finally
            {
                players.Dispose();
            }

            return false;
        }

        private void DrawPlayerRings(Entity player, float2 position)
        {
            var attack = _entityManager.GetComponentData<AttackStats>(player);
            DrawRing(position, attack.Range, PlayerAttackColor);

            var ability = _entityManager.GetComponentData<Ability>(player);
            DrawRing(position, ability.Radius, PlayerAbilityColor);

            if (_showCollisionRadii)
            {
                var collision = _entityManager.GetComponentData<CollisionRadius>(player);
                DrawRing(position, collision.Value, PlayerCollisionColor);
            }
        }

        private void DrawEnemyRings(float playerRadius)
        {
            var enemies = _enemyQuery.ToEntityArray(Allocator.Temp);
            try
            {
                for (var index = 0; index < enemies.Length; index++)
                {
                    var entity = enemies[index];
                    if (_entityManager.HasComponent<DeadTag>(entity))
                    {
                        continue;
                    }

                    var position = _entityManager.GetComponentData<LocalTransform>(entity).Position.xy;
                    var attack = _entityManager.GetComponentData<AttackStats>(entity);
                    var ownRadius = _entityManager.GetComponentData<CollisionRadius>(entity).Value;
                    var role = _entityManager.GetComponentData<EnemyAi>(entity).Role;

                    var reach = ResolveReach(entity, role, attack.Range, ownRadius, playerRadius);
                    DrawRing(position, reach, ResolveEnemyColor(role));

                    if (_showCollisionRadii)
                    {
                        DrawRing(position, ownRadius, EnemyCollisionColor);
                    }
                }
            }
            finally
            {
                enemies.Dispose();
            }
        }

        /// <summary>
        /// Дистанция, с которой враг фактически наносит урон.
        /// Ближний бой и босс прибавляют радиусы участников, стрелок стреляет по центру цели,
        /// спринтер начинает рывок со своей максимальной дистанции.
        /// </summary>
        private float ResolveReach(Entity entity, EnemyRole role, float attackRange, float ownRadius, float playerRadius)
        {
            switch (role)
            {
                case EnemyRole.Melee:
                case EnemyRole.Boss:
                    return attackRange + ownRadius + playerRadius;

                case EnemyRole.Ranged:
                    return attackRange;

                case EnemyRole.Sprinter:
                    return _entityManager.HasComponent<ChargeAttack>(entity)
                        ? _entityManager.GetComponentData<ChargeAttack>(entity).MaxRange
                        : attackRange;

                default:
                    return attackRange;
            }
        }

        private static Color ResolveEnemyColor(EnemyRole role)
        {
            switch (role)
            {
                case EnemyRole.Ranged:
                    return EnemyRangedColor;

                case EnemyRole.Sprinter:
                    return EnemySprinterColor;

                case EnemyRole.Boss:
                    return EnemyBossColor;

                default:
                    return EnemyMeleeColor;
            }
        }

        private void DrawRing(float2 position, float radius, Color color)
        {
            if (radius <= MinRingRadius)
            {
                return;
            }

            var ring = AcquireRing();
            if (ring == null)
            {
                return;
            }

            ring.transform.position = new Vector3(position.x, position.y, 0f);
            var diameter = radius * RingDiameterScale;
            ring.transform.localScale = new Vector3(diameter, diameter, 1f);
            ring.color = color;
        }

        private SpriteRenderer AcquireRing()
        {
            if (_ringsUsed < _rings.Count)
            {
                var reusable = _rings[_ringsUsed];
                reusable.gameObject.SetActive(true);
                _ringsUsed++;
                return reusable;
            }

            if (_root == null || _ringSprite == null)
            {
                return null;
            }

            var ringObject = new GameObject(RingObjectName, typeof(SpriteRenderer));
            ringObject.transform.SetParent(_root, false);

            var renderer = ringObject.GetComponent<SpriteRenderer>();
            renderer.sprite = _ringSprite;
            renderer.sortingOrder = RingSortingOrder;

            if (_ringMaterial != null)
            {
                renderer.sharedMaterial = _ringMaterial;
            }

            _rings.Add(renderer);
            _ringsUsed++;
            return renderer;
        }

        private void HideAllRings()
        {
            for (var index = 0; index < _rings.Count; index++)
            {
                if (_rings[index].gameObject.activeSelf)
                {
                    _rings[index].gameObject.SetActive(false);
                }
            }

            _ringsUsed = 0;
        }

        private void HideUnusedRings()
        {
            for (var index = _ringsUsed; index < _rings.Count; index++)
            {
                if (_rings[index].gameObject.activeSelf)
                {
                    _rings[index].gameObject.SetActive(false);
                }
            }
        }

        private void HandleToggle()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[ToggleKey].wasPressedThisFrame)
            {
                _visible = !_visible;
            }
        }

        /// <summary>Кольцо рисуется текстурой один раз, дальше переиспользуется всеми индикаторами.</summary>
        private static Sprite CreateRingSprite()
        {
            var texture = new Texture2D(RingTextureSize, RingTextureSize, TextureFormat.RGBA32, false)
            {
                name = RingSpriteName,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[RingTextureSize * RingTextureSize];
            var center = (RingTextureSize - 1) * 0.5f;
            var outerRadius = RingTextureSize * 0.5f - 1f;
            var innerRadius = outerRadius - RingThicknessPixels;

            for (var y = 0; y < RingTextureSize; y++)
            {
                for (var x = 0; x < RingTextureSize; x++)
                {
                    var offsetX = x - center;
                    var offsetY = y - center;
                    var distance = Mathf.Sqrt(offsetX * offsetX + offsetY * offsetY);
                    var alpha = Mathf.Clamp01(outerRadius - distance) *
                                Mathf.Clamp01(distance - innerRadius);
                    var index = y * RingTextureSize + x;
                    pixels[index] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, RingTextureSize, RingTextureSize),
                new Vector2(0.5f, 0.5f),
                RingTextureSize,
                0,
                SpriteMeshType.FullRect);
            sprite.name = RingSpriteName;
            return sprite;
        }

        /// <summary>Материал спрайтов сцены; при отсутствии шейдера работает материал по умолчанию.</summary>
        private static Material CreateRingMaterial()
        {
            var shader = Shader.Find(SpriteLitShaderName);
            if (shader == null)
            {
                shader = Shader.Find(SpriteDefaultShaderName);
            }

            return shader != null ? new Material(shader) : null;
        }
    }
}
