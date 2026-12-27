using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class TimerDisplay : MonoBehaviour
    {
        [SerializeField] private MatchTimer matchTimer;
        [SerializeField] private Text timerText;

        public void Configure(MatchTimer timer)
        {
            matchTimer = timer;
        }

        public void BindTimerText(Text text)
        {
            timerText = text;
        }

        private void Update()
        {
            if (matchTimer == null || timerText == null)
            {
                return;
            }

            timerText.text = matchTimer.FormattedTime;
        }
    }
}
