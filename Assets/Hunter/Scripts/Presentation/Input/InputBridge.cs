using Hunter.Gameplay.Components;
using Hunter.Presentation.Menu;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerInput = Hunter.Gameplay.Components.PlayerInput;

namespace Hunter.Presentation.Input
{
    /// <summary>
    /// Читает ввод через новый Input System и раз в кадр записывает его в ECS.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class InputBridge : MonoBehaviour
    {
        private const string ActionMapName = "Hunter";
        private const string MoveActionName = "Move";
        private const string AimActionName = "Aim";
        private const string AttackActionName = "Attack";
        private const string CharacterAbilityActionName = "AbilityCharacter";
        private const string ShamanAbilityActionName = "AbilityShaman";
        private const string PetAbilityActionName = "AbilityPet";
        private const string ExitActionName = "Exit";

        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private Camera _camera;

        private InputActionMap _actionMap;
        private InputAction _moveAction;
        private InputAction _aimAction;
        private InputAction _attackAction;
        private InputAction _characterAbilityAction;
        private InputAction _shamanAbilityAction;
        private InputAction _petAbilityAction;
        private InputAction _exitAction;
        private EntityManager _entityManager;
        private Entity _playerEntity = Entity.Null;

        private void Awake()
        {
            if (_actions == null)
            {
                Debug.LogError("InputBridge: не назначен InputActionAsset.", this);
                enabled = false;
                return;
            }

            _actionMap = _actions.FindActionMap(ActionMapName, true);
            _moveAction = _actionMap.FindAction(MoveActionName, true);
            _aimAction = _actionMap.FindAction(AimActionName, true);
            _attackAction = _actionMap.FindAction(AttackActionName, true);
            _characterAbilityAction = _actionMap.FindAction(CharacterAbilityActionName, true);
            _shamanAbilityAction = _actionMap.FindAction(ShamanAbilityActionName, true);
            _petAbilityAction = _actionMap.FindAction(PetAbilityActionName, true);
            _exitAction = _actionMap.FindAction(ExitActionName, true);
        }

        private void OnEnable()
        {
            _actionMap?.Enable();
        }

        private void OnDisable()
        {
            _actionMap?.Disable();
        }

        private void Update()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null)
            {
                return;
            }

            _entityManager = world.EntityManager;

            if (_playerEntity == Entity.Null || !_entityManager.Exists(_playerEntity))
            {
                if (!TryResolvePlayer())
                {
                    return;
                }
            }

            var screenPosition = _aimAction.ReadValue<Vector2>();
            var input = new PlayerInput
            {
                Move = _moveAction.ReadValue<Vector2>(),
                Aim = ReadAimWorldPosition(screenPosition),
                AttackHeld = _attackAction.IsPressed(),
                AutoAttack = GameSettings.AutoAttack,
                AbilityPressed = _characterAbilityAction.WasPressedThisFrame(),
                ShamanAbilityPressed = _shamanAbilityAction.WasPressedThisFrame(),
                PetAbilityPressed = _petAbilityAction.WasPressedThisFrame(),
                ExitPressed = _exitAction.WasPressedThisFrame()
            };

            _entityManager.SetComponentData(_playerEntity, input);
        }

        private float2 ReadAimWorldPosition(Vector2 screenPosition)
        {
            if (_camera == null)
            {
                return float2.zero;
            }

            var worldPosition = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 0f));
            return new float2(worldPosition.x, worldPosition.y);
        }

        private bool TryResolvePlayer()
        {
            using var query = _entityManager.CreateEntityQuery(typeof(PlayerTag));
            if (query.IsEmptyIgnoreFilter)
            {
                return false;
            }

            _playerEntity = query.GetSingletonEntity();
            return true;
        }
    }
}
