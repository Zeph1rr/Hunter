using Hunter.Core.Localization;
using Hunter.Presentation.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Tests.PlayMode
{
    /// <summary>
    /// PlayMode-проверки локализации интерфейса: язык по умолчанию, перевод подписи
    /// и мгновенная смена уже нарисованного текста при переключении языка.
    /// </summary>
    public sealed class LocalizationPlayModeTests
    {
        private const string RussianKey = "menu.new_game";
        private const string RussianValue = "Новая игра";
        private const string EnglishValue = "New Game";
        private const string UpperKey = "common.hunt";
        private const string UpperRussianValue = "ОХОТА";
        private const string UpperEnglishValue = "HUNT";

        private string _previousLanguage;

        [SetUp]
        public void SetUp()
        {
            _previousLanguage = LocalizationService.Language;
        }

        [TearDown]
        public void TearDown()
        {
            LocalizationService.SetLanguage(_previousLanguage);
        }

        [Test]
        public void TranslationsResource_LoadsBothLanguages()
        {
            Assert.That(LocalizationService.Languages.Count, Is.EqualTo(2));
            Assert.That(LocalizationService.Languages[0].code, Is.EqualTo(LocalizationService.RussianLanguageCode));
            Assert.That(LocalizationService.Languages[1].code, Is.EqualTo(LocalizationService.EnglishLanguageCode));
        }

        [Test]
        public void DefaultLanguage_IsOneOfSupportedLanguages()
        {
            var language = LocalizationService.Language;
            var isSupported = language == LocalizationService.RussianLanguageCode ||
                              language == LocalizationService.EnglishLanguageCode;

            Assert.That(isSupported, Is.True, language);
        }

        [Test]
        public void LocalizedText_ChangesAlreadyDrawnLabel()
        {
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            try
            {
                var label = labelObject.GetComponent<Text>();
                var localized = labelObject.AddComponent<LocalizedText>();
                localized.SetKey(RussianKey);

                LocalizationService.SetLanguage(LocalizationService.RussianLanguageCode);
                Assert.That(label.text, Is.EqualTo(RussianValue));

                LocalizationService.SetLanguage(LocalizationService.EnglishLanguageCode);
                Assert.That(label.text, Is.EqualTo(EnglishValue));
            }
            finally
            {
                Object.DestroyImmediate(labelObject);
            }
        }

        [Test]
        public void LocalizedText_UppercasesTitle()
        {
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            try
            {
                var label = labelObject.GetComponent<Text>();
                var localized = labelObject.AddComponent<LocalizedText>();
                localized.SetKey(UpperKey, uppercase: true);

                LocalizationService.SetLanguage(LocalizationService.RussianLanguageCode);
                Assert.That(label.text, Is.EqualTo(UpperRussianValue));

                LocalizationService.SetLanguage(LocalizationService.EnglishLanguageCode);
                Assert.That(label.text, Is.EqualTo(UpperEnglishValue));
            }
            finally
            {
                Object.DestroyImmediate(labelObject);
            }
        }
    }
}
