using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class TimerDisplay : MonoBehaviour
    {
        [SerializeField] private MatchTimer matchTimer;
        [SerializeField] private int fontSize = 32;

        private GUIStyle timerStyle;

        public void Configure(MatchTimer timer)
        {
            matchTimer = timer;
        }

        private void OnGUI()
        {
            if (matchTimer == null)
            {
                return;
            }

            if (timerStyle == null)
            {
                timerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = fontSize,
                    fontStyle = FontStyle.Bold
                };
                timerStyle.normal.textColor = Color.white;
            }

            Rect timerRect = new Rect(
                Screen.width * 0.5f - 100f,
                Screen.height * 0.5f - 25f,
                200f,
                50f);
            GUI.Label(
                timerRect,
                matchTimer.FormattedTime,
                timerStyle);
        }
    }
}
