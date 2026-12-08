using System.Collections;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>
    /// Shows the location's arrival line for <see cref="DisplaySeconds"/> and then hides it.
    /// Call <see cref="Bind"/> once at setup to subscribe to <see cref="WorldClock.OnArrival"/>.
    /// </summary>
    public sealed class ArrivalSubtitle : MonoBehaviour
    {
        const float DisplaySeconds = 3f;

        WorldClock? _clock;
        Coroutine? _fadeCoroutine;

        /// <summary>The arrival line currently displayed, or empty when not visible.</summary>
        public string Text { get; private set; } = string.Empty;

        /// <summary>True while the arrival line is being shown.</summary>
        public bool IsVisible { get; private set; }

        /// <summary>Subscribes to <paramref name="clock"/>. Replaces any previous binding.</summary>
        public void Bind(WorldClock clock)
        {
            if (_clock != null) _clock.OnArrival -= HandleArrival;
            _clock = clock;
            _clock.OnArrival += HandleArrival;
        }

        void OnDisable()
        {
            if (_clock != null) _clock.OnArrival -= HandleArrival;
        }

        void HandleArrival(int tickId, string? arrivalLine)
        {
            if (string.IsNullOrEmpty(arrivalLine)) return;
            Text = arrivalLine!;
            IsVisible = true;
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeAfterDelay());
        }

        IEnumerator FadeAfterDelay()
        {
            yield return new WaitForSeconds(DisplaySeconds);
            IsVisible = false;
            Text = string.Empty;
            _fadeCoroutine = null;
        }
    }
}
