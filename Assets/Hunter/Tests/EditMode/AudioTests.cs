using Hunter.Presentation.Audio;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки звуковой системы: полнота реестра клипов и порядок владельцев эмбиента,
    /// благодаря которому меню и загрузочный экран передают костёр без перезапуска.
    /// </summary>
    public sealed class AudioTests
    {
        private const string FirstOwnerName = "Меню";
        private const string SecondOwnerName = "Загрузка";

        [Test]
        public void Catalog_EveryDescribedClipHasResourcePath()
        {
            foreach (var clipId in AudioCatalog.DescribedIds)
            {
                Assert.That(clipId, Is.Not.EqualTo(AudioClipId.None));
                Assert.That(AudioCatalog.TryGetDefinition(clipId, out var definition), Is.True);
                Assert.That(definition.ResourcePath, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public void Catalog_NoneIsNotDescribed()
        {
            Assert.That(AudioCatalog.TryGetDefinition(AudioClipId.None, out _), Is.False);
        }

        [Test]
        public void Catalog_GainStaysWithinVolumeRange()
        {
            foreach (var clipId in AudioCatalog.DescribedIds)
            {
                AudioCatalog.TryGetDefinition(clipId, out var definition);
                Assert.That(definition.Gain, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Catalog_ContainsMenuAndGameplayMusic()
        {
            Assert.That(AudioCatalog.TryGetDefinition(AudioClipId.MusicMainMenu, out var menu), Is.True);
            Assert.That(AudioCatalog.TryGetDefinition(AudioClipId.MusicGameplay, out var gameplay), Is.True);
            Assert.That(menu.ResourcePath, Is.EqualTo("Audio/Music/MainMenu"));
            Assert.That(gameplay.ResourcePath, Is.EqualTo("Audio/Music/Gameplay"));
        }

        [Test]
        public void Catalog_CampfireIsBoostedForQuietRecording()
        {
            Assert.That(AudioCatalog.TryGetDefinition(AudioClipId.AmbientCampfire, out var campfire), Is.True);
            Assert.That(campfire.BoostDecibels, Is.GreaterThan(0f));
        }

        [Test]
        public void Catalog_MusicIsNotBoosted()
        {
            Assert.That(AudioCatalog.TryGetDefinition(AudioClipId.MusicMainMenu, out var menu), Is.True);
            Assert.That(AudioCatalog.TryGetDefinition(AudioClipId.MusicGameplay, out var gameplay), Is.True);
            Assert.That(menu.BoostDecibels, Is.Zero);
            Assert.That(gameplay.BoostDecibels, Is.Zero);
        }

        [Test]
        public void OwnerStack_LastRequestWins()
        {
            var stack = new AudioOwnerStack();
            var firstOwner = new object();
            var secondOwner = new object();

            stack.Request(firstOwner, AudioClipId.AmbientCampfire);
            stack.Request(secondOwner, AudioClipId.AmbientCampfire);

            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.AmbientCampfire));
        }

        [Test]
        public void OwnerStack_EmptyStackWantsNoSound()
        {
            var stack = new AudioOwnerStack();

            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.None));
        }

        [Test]
        public void OwnerStack_RequestWithoutOwnerUsesSharedSlot()
        {
            var stack = new AudioOwnerStack();

            stack.Request(null, AudioClipId.AmbientCampfire);

            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.AmbientCampfire));
            Assert.That(stack.Release(null), Is.True);
            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.None));
        }

        [Test]
        public void OwnerStack_ReleaseFallsBackToPreviousOwner()
        {
            var stack = new AudioOwnerStack();
            var firstOwner = new object();
            var secondOwner = new object();

            stack.Request(firstOwner, AudioClipId.AmbientCampfire);
            stack.Request(secondOwner, AudioClipId.AmbientCampfire);

            Assert.That(stack.Release(secondOwner), Is.True);
            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.AmbientCampfire));

            Assert.That(stack.Release(firstOwner), Is.True);
            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.None));
        }

        [Test]
        public void OwnerStack_ReleaseUnknownOwnerDoesNothing()
        {
            var stack = new AudioOwnerStack();
            stack.Request(FirstOwnerName, AudioClipId.AmbientCampfire);

            Assert.That(stack.Release(SecondOwnerName), Is.False);
            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.AmbientCampfire));
        }

        [Test]
        public void OwnerStack_RepeatedRequestKeepsOwnerPosition()
        {
            var stack = new AudioOwnerStack();
            var firstOwner = new object();
            var secondOwner = new object();

            stack.Request(firstOwner, AudioClipId.AmbientCampfire);
            stack.Request(secondOwner, AudioClipId.AmbientCampfire);
            stack.Request(firstOwner, AudioClipId.AmbientCampfire);

            // Первый владелец снова последний: после снятия второго запроса звук остаётся.
            Assert.That(stack.Release(secondOwner), Is.True);
            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.AmbientCampfire));
        }

        [Test]
        public void OwnerStack_ClearForgetsAllOwners()
        {
            var stack = new AudioOwnerStack();
            stack.Request(FirstOwnerName, AudioClipId.AmbientCampfire);
            stack.Request(SecondOwnerName, AudioClipId.AmbientCampfire);

            stack.Clear();

            Assert.That(stack.Desired, Is.EqualTo(AudioClipId.None));
            Assert.That(stack.Release(FirstOwnerName), Is.False);
        }
    }
}
