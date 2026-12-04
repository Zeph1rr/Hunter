using System;
using System.Collections;
using Hunter.Presentation.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Загрузочный экран: арт на весь экран и подпись «Загрузка…» в правом нижнем углу.
    /// Создаётся <see cref="SceneLoader"/>-ом, переживает смену сцены (DontDestroyOnLoad),
    /// плавно гаснет после загрузки и уничтожает себя.
    /// </summary>
    public sealed class LoadingScreenView : MonoBehaviour
    {
        private const float FadeInSeconds = 0.15f;
        private const float FadeOutSeconds = 0.25f;

        /// <summary>Минимальное время показа, чтобы экран не мигал на быстрой загрузке.</summary>
        private const float MinimumVisibleSeconds = 0.75f;

        private const float FullAlpha = 1f;
        private const float ZeroAlpha = 0f;

        private const string MissingCanvasGroupMessage =
            "LoadingScreenView: в префабе не назначен CanvasGroup, сцена грузится без экрана.";

        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _background;

        private float _shownAt;

        private void Awake()
        {
            FitBackground();
        }

        /// <summary>Показывает экран и начинает загрузку сцены. По завершении вызывает callback.</summary>
        public void Begin(string sceneName, Action onFinished)
        {
            if (_canvasGroup == null)
            {
                // Без CanvasGroup экран не отрисовать: грузим сцену сразу, чтобы игра не застряла.
                Debug.LogError(MissingCanvasGroupMessage, this);
                onFinished?.Invoke();
                Destroy(gameObject);
                SceneManager.LoadScene(sceneName);
                return;
            }

            _shownAt = Time.unscaledTime;
            _canvasGroup.alpha = ZeroAlpha;

            // Экран держит костёр, пока открыт: переход из меню и обратно не обрывает звук.
            AudioService.RequestAmbient(this, AudioClipId.AmbientCampfire);

            StartCoroutine(LoadRoutine(sceneName, onFinished));
        }

        private void OnDestroy()
        {
            AudioService.ReleaseAmbient(this);
        }

        /// <summary>
        /// Арт 16:9 заполняет экран с обрезкой краёв, а не с полями:
        /// AspectRatioFitter в режиме EnvelopeParent масштабирует картинку по большей стороне.
        /// </summary>
        private void FitBackground()
        {
            if (_background == null || _background.sprite == null)
            {
                return;
            }

            var fitter = _background.GetComponent<AspectRatioFitter>();
            if (fitter == null)
            {
                fitter = _background.gameObject.AddComponent<AspectRatioFitter>();
            }

            var art = _background.sprite.rect;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = art.height > 0f ? art.width / art.height : 1f;
        }

        private IEnumerator LoadRoutine(string sceneName, Action onFinished)
        {
            yield return Fade(FullAlpha, FadeInSeconds);

            var operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                // Сцена не добавлена в Build Settings: держать экран бессмысленно.
                SceneLoader.ReportMissingScene(sceneName);
                yield return Fade(ZeroAlpha, FadeOutSeconds);
                Finish(onFinished);
                yield break;
            }

            while (!operation.isDone)
            {
                yield return null;
            }

            var elapsed = Time.unscaledTime - _shownAt;
            if (elapsed < MinimumVisibleSeconds)
            {
                yield return new WaitForSecondsRealtime(MinimumVisibleSeconds - elapsed);
            }

            yield return Fade(ZeroAlpha, FadeOutSeconds);
            Finish(onFinished);
        }

        private IEnumerator Fade(float targetAlpha, float duration)
        {
            var startAlpha = _canvasGroup.alpha;
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;
        }

        private void Finish(Action onFinished)
        {
            onFinished?.Invoke();
            Destroy(gameObject);
        }
    }
}
