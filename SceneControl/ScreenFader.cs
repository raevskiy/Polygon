using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KopliSoft.SceneControl
{
    /// <summary>
    /// Hides an abrupt change, such as a teleport, behind a fade to black: fades out, runs the action, fades back in.
    /// Creates its own overlay on first use, so it needs no setup in the scene.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        private const float FadeOutDuration = 0.3f;
        private const float FadeInDuration = 1f;
        private const int SortingOrder = short.MaxValue;

        private static ScreenFader instance;

        private readonly Queue<Action> pending = new Queue<Action>();
        private Image image;
        private Coroutine running;

        /// <summary>True from the start of a fade to black until the screen is clear again.</summary>
        public static bool IsFading
        {
            get { return instance != null && instance.running != null; }
        }

        /// <summary>Fades to black, runs the action, fades back in. Actions that arrive meanwhile share the same fade.</summary>
        public static void Run(Action action)
        {
            if (instance == null)
            {
                instance = Create();
            }
            instance.pending.Enqueue(action);
            if (instance.running == null)
            {
                instance.running = instance.StartCoroutine(instance.Process());
            }
        }

        /// <summary>Runs the action behind the fade in progress, or right now if the screen is not fading to black.</summary>
        public static void RunBehindFade(Action action)
        {
            if (instance != null && instance.pending.Count > 0)
            {
                instance.pending.Enqueue(action);
            }
            else
            {
                action();
            }
        }

        private static ScreenFader Create()
        {
            var overlay = new GameObject("ScreenFader", typeof(Canvas), typeof(Image), typeof(ScreenFader));
            overlay.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.GetComponent<Canvas>().sortingOrder = SortingOrder;
            var fader = overlay.GetComponent<ScreenFader>();
            fader.image = overlay.GetComponent<Image>();
            fader.image.color = new Color(0f, 0f, 0f, 0f);
            fader.image.raycastTarget = false;
            fader.image.enabled = false;
            return fader;
        }

        private IEnumerator Process()
        {
            image.enabled = true;
            while (pending.Count > 0)
            {
                yield return FadeTo(1f, FadeOutDuration);
                while (pending.Count > 0)
                {
                    RunSafely(pending.Dequeue());
                }
                // Let the new place render before it is revealed.
                yield return null;
                yield return null;
                yield return FadeTo(0f, FadeInDuration);
            }
            image.enabled = false;
            running = null;
        }

        private IEnumerator FadeTo(float alpha, float duration)
        {
            var color = image.color;
            // An action arriving during the fade in turns it back to black.
            while (!Mathf.Approximately(color.a, alpha) && (alpha > 0f || pending.Count == 0))
            {
                color.a = Mathf.MoveTowards(color.a, alpha, Time.unscaledDeltaTime / duration);
                image.color = color;
                yield return null;
            }
        }

        private static void RunSafely(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                // A failed action must not leave the screen black.
                Debug.LogException(e);
            }
        }
    }
}
