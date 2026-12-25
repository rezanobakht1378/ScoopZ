using System;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class MatchTimer : MonoBehaviour
    {
        public enum SessionType
        {
            MainMatch,
            Overtime1,
            Overtime2,
            MatchFinished
        }

        [SerializeField] private float mainMatchDuration = 180f;
        [SerializeField] private float overtime1Duration = 60f;
        [SerializeField] private float overtime2Duration = 60f;

        private SessionType currentSession = SessionType.MainMatch;
        private float remainingSeconds;
        private bool running;
        private bool paused;

        public SessionType CurrentSession => currentSession;
        public float RemainingSeconds => remainingSeconds;
        public bool IsRunning => running && !paused;
        public string FormattedTime => FormatTime(remainingSeconds);

        public event Action<SessionType, float> SessionStarted;
        public event Action<SessionType> SessionExpired;
        public event Action<float> TimeChanged;

        public void Configure(
            float mainDuration,
            float firstOvertimeDuration,
            float secondOvertimeDuration)
        {
            mainMatchDuration = mainDuration;
            overtime1Duration = firstOvertimeDuration;
            overtime2Duration = secondOvertimeDuration;
        }

        public void StartMainMatch()
        {
            StartSession(
                SessionType.MainMatch,
                mainMatchDuration);
        }

        public void StartOvertime1()
        {
            StartSession(
                SessionType.Overtime1,
                overtime1Duration);
        }

        public void StartOvertime2()
        {
            StartSession(
                SessionType.Overtime2,
                overtime2Duration);
        }

        public void Pause()
        {
            paused = true;
        }

        public void Resume()
        {
            paused = false;
        }

        public void ResetTimer()
        {
            running = false;
            paused = false;
            remainingSeconds = 0f;
            currentSession = SessionType.MatchFinished;
            TimeChanged?.Invoke(0f);
        }

        private void Start()
        {
            StartMainMatch();
        }

        private void Update()
        {
            if (!running || paused)
            {
                return;
            }

            remainingSeconds = Mathf.Max(
                0f,
                remainingSeconds - Time.unscaledDeltaTime);
            TimeChanged?.Invoke(remainingSeconds);

            if (remainingSeconds <= 0f)
            {
                running = false;
                SessionExpired?.Invoke(currentSession);
            }
        }

        private void StartSession(
            SessionType session,
            float duration)
        {
            currentSession = session;
            remainingSeconds = Mathf.Max(0f, duration);
            running = true;
            paused = false;
            SessionStarted?.Invoke(currentSession, remainingSeconds);
            TimeChanged?.Invoke(remainingSeconds);
        }

        public static string FormatTime(float seconds)
        {
            int roundedSeconds =
                Mathf.CeilToInt(Mathf.Max(0f, seconds));
            int minutes = roundedSeconds / 60;
            int remaining = roundedSeconds % 60;
            return $"{minutes:00}:{remaining:00}";
        }
    }
}
