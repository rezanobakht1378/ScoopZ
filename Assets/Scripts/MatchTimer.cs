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
            Overtime,
            MatchFinished
        }

        [SerializeField] private float mainMatchDuration = 120f;
        [SerializeField] private float overtimeDuration = 60f;
        [SerializeField] private float overtimeFillDuration = 1f;

        private SessionType currentSession = SessionType.MainMatch;
        private float remainingSeconds;
        private bool running;
        private bool paused;
        private bool fillingOvertime;
        private float overtimeFillElapsed;

        public SessionType CurrentSession => currentSession;
        public float RemainingSeconds => remainingSeconds;
        public bool IsRunning => running && !paused;
        public bool IsFillingOvertime => fillingOvertime;
        public string FormattedTime => FormatTime(remainingSeconds);

        public event Action<SessionType, float> SessionStarted;
        public event Action<SessionType> SessionExpired;
        public event Action<float> TimeChanged;

        public void Configure(
            float mainDuration,
            float overtimeSeconds)
        {
            mainMatchDuration = mainDuration;
            overtimeDuration = overtimeSeconds;
        }

        public void StartMainMatch()
        {
            fillingOvertime = false;
            StartSession(
                SessionType.MainMatch,
                mainMatchDuration);
        }

        public void StartOvertime()
        {
            currentSession = SessionType.Overtime;
            remainingSeconds = 0f;
            running = true;
            paused = false;
            fillingOvertime = true;
            overtimeFillElapsed = 0f;
            SessionStarted?.Invoke(currentSession, overtimeDuration);
            TimeChanged?.Invoke(remainingSeconds);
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
            fillingOvertime = false;
            remainingSeconds = 0f;
            currentSession = SessionType.MatchFinished;
            TimeChanged?.Invoke(0f);
        }

        private void Start()
        {
            ResetTimer();
        }

        private void Update()
        {
            if (!running || paused)
            {
                return;
            }

            if (fillingOvertime)
            {
                float duration = Mathf.Max(0.05f, overtimeFillDuration);
                overtimeFillElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(overtimeFillElapsed / duration);
                remainingSeconds = Mathf.Lerp(
                    0f,
                    Mathf.Max(0f, overtimeDuration),
                    t);
                TimeChanged?.Invoke(remainingSeconds);
                if (t >= 1f)
                {
                    fillingOvertime = false;
                    remainingSeconds = Mathf.Max(0f, overtimeDuration);
                    TimeChanged?.Invoke(remainingSeconds);
                }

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
