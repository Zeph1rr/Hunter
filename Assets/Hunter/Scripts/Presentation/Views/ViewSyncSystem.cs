using System.Collections.Generic;
using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hunter.Presentation.Views
{
    /// <summary>
    /// Синхронизирует позиции, цвет и масштаб ECS-сущностей с GameObject-представлениями.
    /// Только читает ECS и не меняет состояние симуляции.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class ViewSyncSystem : SystemBase
    {
        private const float DeadAlpha = 0.35f;
        private const float DefaultViewScale = 1f;
        private const float TelegraphPulseSpeed = 12f;
        private const float TelegraphPulseMin = 0.35f;
        private const float TelegraphPulseMax = 1f;

        private static readonly Color NormalColor = Color.white;
        private static readonly Color HitColor = new Color(1f, 0.35f, 0.35f, 1f);
        private static readonly Color DeadColor = new Color(1f, 1f, 1f, DeadAlpha);
        private static readonly Color TelegraphColor = new Color(0.45f, 0.95f, 1f, 1f);
        private static readonly Color DashColor = new Color(1f, 0.98f, 0.75f, 1f);
        private static readonly Color RecoverColor = new Color(0.78f, 0.84f, 0.95f, 1f);

        private sealed class ViewInstance
        {
            public GameObject Instance;
            public SpriteRenderer Renderer;
            public int ViewId;
        }

        private readonly Dictionary<Entity, ViewInstance> _activeViews = new();
        private readonly Dictionary<int, Stack<ViewInstance>> _pool = new();
        private readonly List<Entity> _destroyedEntities = new();

        private EntityQuery _viewQuery;
        private ViewPrefabRegistry _registry;
        private Transform _root;

        /// <summary>Передаёт системе реестр prefab-ов и корневой Transform созданных объектов.</summary>
        public void Initialize(ViewPrefabRegistry registry, Transform root)
        {
            // Корень меняется при повторном входе в Gameplay: старые представления уничтожены вместе со сценой.
            if (_root != root)
            {
                ReleaseAllSceneViews();
            }

            _registry = registry;
            _root = root;
        }

        /// <summary>Забывает представления прошлой сцены, не трогая уже уничтоженные объекты.</summary>
        private void ReleaseAllSceneViews()
        {
            _activeViews.Clear();

            foreach (var pool in _pool.Values)
            {
                pool.Clear();
            }
        }

        protected override void OnCreate()
        {
            _viewQuery = GetEntityQuery(
                ComponentType.ReadOnly<ViewId>(),
                ComponentType.ReadOnly<LocalTransform>());
        }

        protected override void OnUpdate()
        {
            if (_registry == null || _root == null)
            {
                return;
            }

            var entities = _viewQuery.ToEntityArray(Allocator.Temp);
            for (var index = 0; index < entities.Length; index++)
            {
                var entity = entities[index];
                var viewId = EntityManager.GetComponentData<ViewId>(entity).Value;
                var position = EntityManager.GetComponentData<LocalTransform>(entity).Position;

                if (!_activeViews.TryGetValue(entity, out var view))
                {
                    view = AcquireView(viewId);
                    if (view == null)
                    {
                        continue;
                    }

                    _activeViews.Add(entity, view);
                }

                view.Instance.transform.position = new Vector3(position.x, position.y, 0f);
                ApplyLook(entity, view);
            }

            entities.Dispose();
            ReleaseDestroyedViews();
        }

        /// <summary>
        /// Переносит на представление цвет сущности: базовый оттенок состояния
        /// (обычный, попадание, смерть), умноженный на необязательный ViewTint,
        /// и необязательный ViewScale.
        /// </summary>
        private void ApplyLook(Entity entity, ViewInstance view)
        {
            var color = ResolveBaseColor(entity);

            if (EntityManager.HasComponent<ViewTint>(entity))
            {
                var tint = EntityManager.GetComponentData<ViewTint>(entity).Value;
                color *= new Color(tint.x, tint.y, tint.z, tint.w);
            }

            if (view.Renderer != null)
            {
                view.Renderer.color = color;
            }

            var scale = EntityManager.HasComponent<ViewScale>(entity)
                ? EntityManager.GetComponentData<ViewScale>(entity).Value
                : DefaultViewScale;

            view.Instance.transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Базовый цвет представления по состоянию сущности.</summary>
        private Color ResolveBaseColor(Entity entity)
        {
            if (EntityManager.HasComponent<DeadTag>(entity))
            {
                return DeadColor;
            }

            if (EntityManager.HasComponent<HitFlash>(entity) &&
                EntityManager.GetComponentData<HitFlash>(entity).Timer > 0f)
            {
                return HitColor;
            }

            if (EntityManager.HasComponent<EnemyAi>(entity) &&
                EntityManager.HasComponent<ChargeAttack>(entity))
            {
                return ResolveSprinterColor(entity);
            }

            return NormalColor;
        }

        /// <summary>
        /// Цвет спринтера по этапу рывка: подготовка пульсирует, рывок яркий,
        /// восстановление приглушённое — так игрок видит окно уязвимости.
        /// </summary>
        private Color ResolveSprinterColor(Entity entity)
        {
            var state = EntityManager.GetComponentData<EnemyAi>(entity).State;

            switch (state)
            {
                case EnemyState.Telegraph:
                    var pulse = Mathf.PingPong((float)World.Time.ElapsedTime * TelegraphPulseSpeed, 1f);
                    var blend = TelegraphPulseMin + pulse * (TelegraphPulseMax - TelegraphPulseMin);
                    return Color.Lerp(NormalColor, TelegraphColor, blend);

                case EnemyState.Dash:
                    return DashColor;

                case EnemyState.Recover:
                    return RecoverColor;

                default:
                    return NormalColor;
            }
        }

        private ViewInstance AcquireView(int viewId)
        {
            if (_pool.TryGetValue(viewId, out var pool) && pool.Count > 0)
            {
                var pooledView = pool.Pop();

                // Представление могло быть уничтожено вместе со сценой — такое в пул не возвращаем.
                if (pooledView.Instance != null)
                {
                    pooledView.Instance.SetActive(true);
                    return pooledView;
                }
            }

            if (!_registry.TryGetPrefab(viewId, out var prefab))
            {
                Debug.LogError($"ViewSyncSystem: для ViewId {viewId} не найден prefab.");
                return null;
            }

            var instance = Object.Instantiate(prefab, _root);
            instance.name = $"{prefab.name}_{viewId}";
            return new ViewInstance
            {
                Instance = instance,
                Renderer = instance.GetComponent<SpriteRenderer>(),
                ViewId = viewId
            };
        }

        private void ReleaseDestroyedViews()
        {
            _destroyedEntities.Clear();
            foreach (var pair in _activeViews)
            {
                if (!EntityManager.Exists(pair.Key))
                {
                    _destroyedEntities.Add(pair.Key);
                }
            }

            foreach (var entity in _destroyedEntities)
            {
                var view = _activeViews[entity];

                // Сцена могла уничтожить GameObject раньше, чем сущность: такое представление не переиспользуем.
                if (view.Instance != null)
                {
                    view.Instance.SetActive(false);

                    if (!_pool.TryGetValue(view.ViewId, out var pool))
                    {
                        pool = new Stack<ViewInstance>();
                        _pool.Add(view.ViewId, pool);
                    }

                    pool.Push(view);
                }

                _activeViews.Remove(entity);
            }
        }
    }
}
