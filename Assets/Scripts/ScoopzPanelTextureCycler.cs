using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class ScoopzPanelTextureCycler : MonoBehaviour
    {
        [SerializeField] private RawImage panelImage;
        [SerializeField] private MeshRenderer panelRenderer;
        [SerializeField] private Texture2D[] textures;
        [SerializeField] private float cycleSeconds = 7f;

        private readonly List<int> remainingIndices = new List<int>();
        private float cycleTimer;
        private int lastTextureIndex = -1;

        private void Awake()
        {
            if (panelRenderer == null)
            {
                panelRenderer = GetComponent<MeshRenderer>();
            }

            if (panelRenderer != null)
            {
                panelRenderer.enabled = false;
            }
        }

        private void OnEnable()
        {
            cycleTimer = 0f;
            ShowNextTexture();
        }

        private void Update()
        {
            if (panelImage == null ||
                textures == null ||
                textures.Length == 0)
            {
                return;
            }

            cycleTimer += Time.unscaledDeltaTime;
            float interval = Mathf.Max(0.1f, cycleSeconds);
            if (cycleTimer < interval)
            {
                return;
            }

            cycleTimer = 0f;
            ShowNextTexture();
        }

        private void ShowNextTexture()
        {
            int textureIndex = TakeNextTextureIndex();
            if (textureIndex < 0)
            {
                return;
            }

            Texture2D texture = textures[textureIndex];
            if (texture == null || panelImage == null)
            {
                return;
            }

            lastTextureIndex = textureIndex;
            panelImage.texture = texture;
        }

        private int TakeNextTextureIndex()
        {
            if (textures == null || textures.Length == 0)
            {
                return -1;
            }

            if (remainingIndices.Count == 0)
            {
                RefillBag();
            }

            if (remainingIndices.Count == 0)
            {
                return -1;
            }

            int last = remainingIndices.Count - 1;
            int textureIndex = remainingIndices[last];
            remainingIndices.RemoveAt(last);
            return textureIndex;
        }

        private void RefillBag()
        {
            remainingIndices.Clear();
            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] != null)
                {
                    remainingIndices.Add(i);
                }
            }

            for (int i = remainingIndices.Count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                int current = remainingIndices[i];
                remainingIndices[i] = remainingIndices[swapIndex];
                remainingIndices[swapIndex] = current;
            }

            if (remainingIndices.Count > 1 &&
                remainingIndices[remainingIndices.Count - 1] == lastTextureIndex)
            {
                int swapIndex = remainingIndices.Count - 2;
                int current = remainingIndices[remainingIndices.Count - 1];
                remainingIndices[remainingIndices.Count - 1] =
                    remainingIndices[swapIndex];
                remainingIndices[swapIndex] = current;
            }
        }
    }
}
