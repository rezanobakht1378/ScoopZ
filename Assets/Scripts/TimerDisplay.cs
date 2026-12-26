using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class TimerDisplay : MonoBehaviour
    {
        [SerializeField] private MatchTimer matchTimer;
        [SerializeField] private int fontSize = 32;
        [SerializeField] private float topMargin = 20f;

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

            GUI.depth = -1000;

            Rect timerRect = new Rect(
                Screen.width * 0.5f - 100f,
                topMargin,
                200f,
                50f);
            GUI.Label(
                timerRect,
                matchTimer.FormattedTime,
                timerStyle);
        }
    }
}
