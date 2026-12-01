using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки ассета управления: три слота способностей должны быть
    /// привязаны к клавишам 1, 2 и 3, а старые привязки — убраны.
    /// </summary>
    public sealed class InputActionsTests
    {
        private const string ActionsPath = "Assets/Hunter/Input/HunterInputActions.inputactions";
        private const string ActionMapName = "Hunter";
        private const string CharacterActionName = "AbilityCharacter";
        private const string ShamanActionName = "AbilityShaman";
        private const string PetActionName = "AbilityPet";
        private const string FirstSlotBinding = "<Keyboard>/1";
        private const string SecondSlotBinding = "<Keyboard>/2";
        private const string ThirdSlotBinding = "<Keyboard>/3";

        [Test]
        public void AbilitySlots_AreBoundToDigitKeys()
        {
            var map = LoadMap();

            AssertSlot(map, CharacterActionName, FirstSlotBinding);
            AssertSlot(map, ShamanActionName, SecondSlotBinding);
            AssertSlot(map, PetActionName, ThirdSlotBinding);
        }

        [Test]
        public void AbilitySlots_DoNotUseMouseOrSpace()
        {
            var map = LoadMap();
            var actions = new[] { CharacterActionName, ShamanActionName, PetActionName };

            for (var index = 0; index < actions.Length; index++)
            {
                var action = map.FindAction(actions[index], true);
                for (var binding = 0; binding < action.bindings.Count; binding++)
                {
                    var path = action.bindings[binding].path;
                    Assert.That(path, Is.Not.EqualTo("<Mouse>/rightButton"));
                    Assert.That(path, Is.Not.EqualTo("<Keyboard>/space"));
                }
            }
        }

        private static InputActionMap LoadMap()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            Assert.That(asset, Is.Not.Null, $"Не найден ассет управления: {ActionsPath}");

            var map = asset.FindActionMap(ActionMapName, false);
            Assert.That(map, Is.Not.Null, $"В ассете управления нет карты {ActionMapName}");
            return map;
        }

        private static void AssertSlot(InputActionMap map, string actionName, string expectedPath)
        {
            var action = map.FindAction(actionName, false);
            Assert.That(action, Is.Not.Null, $"В карте {ActionMapName} нет действия {actionName}");

            var hasBinding = false;
            for (var index = 0; index < action.bindings.Count; index++)
            {
                if (action.bindings[index].path == expectedPath)
                {
                    hasBinding = true;
                    break;
                }
            }

            Assert.That(hasBinding, Is.True, $"Действие {actionName} не привязано к {expectedPath}");
        }
    }
}
