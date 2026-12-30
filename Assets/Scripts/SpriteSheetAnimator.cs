using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RawImage))]
    public sealed class SpriteSheetAnimator : MonoBehaviour
    {
        [SerializeField] private Texture2D spriteSheet;
        [SerializeField] private int columns = 6;
        [SerializeField] private int rows = 6;
        [SerializeField] private float framesPerSecond = 12f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool keyBlackBackground = true;
        [SerializeField] private int blackKeyThreshold = 18;

        private RawImage image;
        private Texture2D playbackTexture;
        private int frameCount;
        private float elapsed;
        private bool driveFromProgress;

        public int FrameCount => Mathf.Max(1, columns) * Mathf.Max(1, rows);

        public void Configure(
            Texture2D sheet,
            int sheetColumns,
            int sheetRows)
        {
            columns = Mathf.Max(1, sheetColumns);
            rows = Mathf.Max(1, sheetRows);
            if (spriteSheet != sheet)
            {
                SetSpriteSheet(sheet);
                return;
            }

            elapsed = 0f;
            PreparePlaybackTexture();
            ApplyFrame(0);
        }

        public void SetSpriteSheet(Texture2D sheet)
        {
            if (sheet == null || spriteSheet == sheet)
            {
                return;
            }

            Texture2D previousSheet = spriteSheet;
            spriteSheet = sheet;
            elapsed = 0f;
            ReleasePlaybackTexture(previousSheet);
            PreparePlaybackTexture();
            ApplyFrame(0);
        }

        public void StopAndDetach()
        {
            spriteSheet = null;
            driveFromProgress = false;
            if (enabled)
            {
                enabled = false;
            }
            else
            {
                ReleasePlaybackTexture();
            }

            if (image == null)
            {
                image = GetComponent<RawImage>();
            }

            if (image != null)
            {
                image.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        public void SetLoop(bool shouldLoop)
        {
            loop = shouldLoop;
        }

        public void SetFramesPerSecond(float fps)
        {
            framesPerSecond = Mathf.Max(0.01f, fps);
        }

        public void SetKeyBlackBackground(bool enabled)
        {
            if (keyBlackBackground == enabled)
            {
                return;
            }

            keyBlackBackground = enabled;
            ReleasePlaybackTexture();
            PreparePlaybackTexture();
            ApplyFrame(0);
        }

        public void SetDriveFromProgress(bool enabled)
        {
            driveFromProgress = enabled;
        }

        public void SetFrame(int frame)
        {
            PreparePlaybackTexture();
            ApplyFrame(Mathf.Clamp(frame, 0, FrameCount - 1));
        }

        public void SetProgress(float progress01)
        {
            int lastFrame = FrameCount - 1;
            int frame = Mathf.Clamp(
                Mathf.FloorToInt(Mathf.Clamp01(progress01) * FrameCount),
                0,
                lastFrame);
            if (progress01 >= 1f)
            {
                frame = lastFrame;
            }

            SetFrame(frame);
        }

        private void Awake()
        {
            image = GetComponent<RawImage>();
        }

        private void OnEnable()
        {
            if (image == null)
            {
                image = GetComponent<RawImage>();
            }

            PreparePlaybackTexture();
            ApplyFrame(0);
        }

        private void OnDisable()
        {
            RestoreSourceTexture();
            ReleasePlaybackTexture();
        }

        private void OnDestroy()
        {
            RestoreSourceTexture();
            ReleasePlaybackTexture();
        }

        private void Update()
        {
            if (!Application.isPlaying ||
                driveFromProgress ||
                image == null ||
                frameCount <= 0 ||
                framesPerSecond <= 0f)
            {
                return;
            }

            elapsed += Time.deltaTime;
            int frame = Mathf.FloorToInt(elapsed * framesPerSecond);
            if (loop)
            {
                frame %= frameCount;
            }
            else
            {
                frame = Mathf.Min(frame, frameCount - 1);
            }

            ApplyFrame(frame);
        }

        private void PreparePlaybackTexture()
        {
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            frameCount = columns * rows;

            if (spriteSheet == null)
            {
                frameCount = 0;
                return;
            }

            if (!Application.isPlaying)
            {
                RestoreSourceTexture();
                return;
            }

            if (playbackTexture == null)
            {
                playbackTexture =
                    keyBlackBackground && spriteSheet.isReadable
                        ? CreateKeyedTexture(spriteSheet)
                        : spriteSheet;
            }

            if (image != null)
            {
                image.texture = playbackTexture;
            }
        }

        private Texture2D CreateKeyedTexture(Texture2D source)
        {
            Texture2D keyed = new Texture2D(
                source.width,
                source.height,
                TextureFormat.RGBA32,
                false);
            keyed.filterMode = source.filterMode;
            keyed.wrapMode = TextureWrapMode.Clamp;
            keyed.hideFlags = HideFlags.HideAndDontSave;

            Color32[] pixels = source.GetPixels32();
            Color32 key = pixels.Length > 0
                ? pixels[0]
                : new Color32(0, 0, 0, 255);
            int threshold = Mathf.Clamp(blackKeyThreshold, 0, 255);
            int fadeEnd = Mathf.Min(255, threshold + 12);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                int distance = Mathf.Max(
                    Mathf.Abs(pixel.r - key.r),
                    Mathf.Max(
                        Mathf.Abs(pixel.g - key.g),
                        Mathf.Abs(pixel.b - key.b)));
                if (distance <= threshold)
                {
                    pixel.a = 0;
                }
                else if (distance < fadeEnd)
                {
                    float fade =
                        (distance - threshold) / (float)(fadeEnd - threshold);
                    pixel.a = (byte)Mathf.RoundToInt(pixel.a * fade);
                }

                pixels[i] = pixel;
            }

            keyed.SetPixels32(pixels);
            keyed.Apply(false, true);
            return keyed;
        }

        private void ApplyFrame(int frame)
        {
            if (image == null || columns <= 0 || rows <= 0)
            {
                return;
            }

            int column = frame % columns;
            int row = frame / columns;
            float width = 1f / columns;
            float height = 1f / rows;
            image.uvRect = new Rect(
                column * width,
                1f - (row + 1) * height,
                width,
                height);
        }

        private void RestoreSourceTexture()
        {
            if (image != null && spriteSheet != null)
            {
                image.texture = spriteSheet;
            }
        }

        private void ReleasePlaybackTexture()
        {
            ReleasePlaybackTexture(spriteSheet);
        }

        private void ReleasePlaybackTexture(Texture2D sourceSheet)
        {
            if (playbackTexture == null || playbackTexture == sourceSheet)
            {
                playbackTexture = null;
                return;
            }

            bool runtimeCopy =
                (playbackTexture.hideFlags & HideFlags.HideAndDontSave) != 0;
            if (runtimeCopy)
            {
                if (Application.isPlaying)
                {
                    Destroy(playbackTexture);
                }
                else
                {
                    DestroyImmediate(playbackTexture);
                }
            }

            playbackTexture = null;
        }
    }
}
