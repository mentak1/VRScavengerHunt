using System;
using UnityEngine;

namespace VRScavengerHunt
{
    /// <summary>
    /// Manages the game timer, including starting, stopping, and tracking remaining time.
    /// </summary>
    [AddComponentMenu("VRScavengerHunt/Game Systems/Timer Manager")]
    [DisallowMultipleComponent]
    public class TimerManager : MonoBehaviour
    {
        public static TimerManager Instance { get; private set; } // Singleton instance of the TimerManager.
        public float RemainingSeconds { get; private set; } // The remaining time in seconds.
        public float TotalSeconds { get; private set; } // The maximum time allowed, in seconds.
        public bool IsRunning { get; private set; } // Indicates whether the timer is currently running.
        public bool HasTimer { get; private set; } // Indicates whether a timer has been set.
        public event Action<float> TimeChanged; // Event triggered whenever the remaining time changes.
        public event Action TimeExpired; // Event triggered when the timer reaches zero.

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void Stop() => IsRunning = false; // Stops the timer without resetting the remaining time.
        public void Pause() => IsRunning = false; // Pauses the timer without resetting the remaining time.
        // Begins the timer with the specified duration in seconds. If the duration is zero or negative, the timer will not run.
        public void Begin(float durationSeconds)
        {
            HasTimer = durationSeconds > 0f && durationSeconds != float.PositiveInfinity;
            RemainingSeconds = Mathf.Max(0f, durationSeconds);
            TotalSeconds = RemainingSeconds;
            IsRunning = HasTimer;
            TimeChanged?.Invoke(RemainingSeconds);
        }

        // Resumes the timer if it was previously paused and there is remaining time.
        public void Resume()
        {
            if (HasTimer && RemainingSeconds > 0f) IsRunning = true;
        }

        // Updates the timer each frame, reducing the remaining time and triggering events as necessary.
        private void Update()
        {
            if (!IsRunning) return;

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
            TimeChanged?.Invoke(RemainingSeconds);

            if (RemainingSeconds <= 0f)
            {
                IsRunning = false;
                TimeExpired?.Invoke();
            }
        }
        
        private void OnDestroy()
        {
            if (Instance != null && Instance == this)
            {
                Instance = null;
            }
        }
    }
}
