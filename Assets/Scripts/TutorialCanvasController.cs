using TMPro;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class TutorialCanvasController : MonoBehaviour
    {
        [SerializeField] private TMP_Text tutorialText;
        [SerializeField] [TextArea] private string[] tutorialTips;
        [SerializeField] private float tipDuration = 3f;

        private int tipIndex;
        private float tipTimer;
        private bool cycling;

        private void Awake()
        {
            if (tutorialText == null)
            {
                tutorialText = GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void OnEnable()
        {
            BeginTips();
        }

        private void OnDisable()
        {
            cycling = false;
        }

        private void Update()
        {
            if (!cycling ||
                tutorialTips == null ||
                tutorialTips.Length <= 1 ||
                tipDuration <= 0f)
            {
                return;
            }

            tipTimer += Time.deltaTime;
            if (tipTimer < tipDuration)
            {
                return;
            }

            tipTimer = 0f;
            tipIndex = (tipIndex + 1) % tutorialTips.Length;
            ShowTip(tipIndex);
        }

        public void BeginTips()
        {
            tipIndex = 0;
            tipTimer = 0f;
            cycling = tutorialTips != null && tutorialTips.Length > 0;
            if (cycling)
            {
                ShowTip(0);
            }
            else if (tutorialText != null)
            {
                tutorialText.text = string.Empty;
            }
        }

        private void ShowTip(int index)
        {
            if (tutorialText == null ||
                tutorialTips == null ||
                index < 0 ||
                index >= tutorialTips.Length)
            {
                return;
            }

            tutorialText.text = tutorialTips[index] ?? string.Empty;
        }
    }
}
