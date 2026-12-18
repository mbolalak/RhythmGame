using System.IO;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menampilkan gambar background beatmap (dari [Events]) beserta overlay dim transparan agar note tetap kontras.
    /// </summary>
    public class BackgroundController : MonoBehaviour
    {
        private const int BackgroundSortingOrder = -32500;
        private const int DimSortingOrder = -32499;

        [Header("Default Background")]
        [SerializeField] private Sprite defaultBackgroundSprite;

        [Header("Background Dim")]
        [SerializeField, Range(0f, 0.95f)] private float gameplayDimAlpha = 0.72f;
        [SerializeField, Range(0f, 0.95f)] private float menuDimAlpha = 0.38f;
        [SerializeField] private float dimTransitionSpeed = 8f;

        private GameObject backgroundRoot;
        private SpriteRenderer backgroundRenderer;
        private SpriteRenderer dimRenderer;
        private Camera mainCamera;

        private Texture2D runtimeBgTexture;
        private Sprite runtimeBgSprite;
        private Texture2D runtimeDimTexture;
        private Sprite runtimeDimSprite;

        private float currentDimAlpha = 0.38f;
        private float lastCamHeight = -1f;
        private float lastCamAspect = -1f;
        private Vector3 lastCamPos;

        private void Awake()
        {
#if UNITY_EDITOR
            ResolveEditorFallbackSprite();
#endif
            EnsureRenderers();
            ApplyFallbackBackground();
        }

        private void Start()
        {
            mainCamera = Camera.main;
            FitToCamera(force: true);
        }

        private void LateUpdate()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            UpdateDimAlpha();
            FitToCamera(force: false);
        }

        private void OnDestroy()
        {
            ReleaseRuntimeBackground();

            if (runtimeDimSprite != null)
            {
                Destroy(runtimeDimSprite);
                runtimeDimSprite = null;
            }

            if (runtimeDimTexture != null)
            {
                Destroy(runtimeDimTexture);
                runtimeDimTexture = null;
            }

            if (backgroundRoot != null)
            {
                Destroy(backgroundRoot);
                backgroundRoot = null;
            }
        }

        /// <summary>
        /// Memuat gambar background beatmap dari StreamingAssets (atau memakai backdrop prosedural jika file tidak ada).
        /// </summary>
        public void LoadBackgroundFromStreamingAssets(string relativePath)
        {
            EnsureRenderers();

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                ApplyFallbackBackground();
                FitToCamera(force: true);
                return;
            }

            string normalized = relativePath.TrimStart('/', '\\').Replace('\\', '/');
            string fullPath = Path.Combine(Application.streamingAssetsPath, normalized);
            if (!File.Exists(fullPath))
            {
                ApplyFallbackBackground();
                FitToCamera(force: true);
                return;
            }

            byte[] bytes = File.ReadAllBytes(fullPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
            if (!tex.LoadImage(bytes, markNonReadable: true))
            {
                Destroy(tex);
                ApplyFallbackBackground();
                FitToCamera(force: true);
                return;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);

            ReleaseRuntimeBackground();
            runtimeBgTexture = tex;
            runtimeBgSprite = sprite;
            backgroundRenderer.sprite = sprite;
            backgroundRenderer.color = Color.white;
            FitToCamera(force: true);
        }

        public float GameplayDimAlpha => gameplayDimAlpha;

        /// <summary>
        /// Mengatur tingkat kegelapan (dim) saat gameplay berlangsung.
        /// </summary>
        public void SetGameplayDim(float dimAlpha)
        {
            gameplayDimAlpha = Mathf.Clamp(dimAlpha, 0f, 0.95f);
        }

        private void EnsureRenderers()
        {
            if (backgroundRoot == null)
            {
                GameObject existingRoot = GameObject.Find("BackgroundRoot");
                backgroundRoot = existingRoot != null ? existingRoot : new GameObject("BackgroundRoot");
            }

            if (backgroundRenderer == null)
            {
                Transform existingBg = backgroundRoot.transform.Find("BeatmapBackground");
                GameObject bgObj = existingBg != null
                    ? existingBg.gameObject
                    : new GameObject("BeatmapBackground", typeof(SpriteRenderer));
                bgObj.transform.SetParent(backgroundRoot.transform, false);
                bgObj.transform.position = new Vector3(0f, 0f, 2f);

                backgroundRenderer = bgObj.GetComponent<SpriteRenderer>();
                backgroundRenderer.sortingOrder = BackgroundSortingOrder;
            }

            if (dimRenderer == null)
            {
                Transform existingDim = backgroundRoot.transform.Find("BackgroundDimOverlay");
                GameObject dimObj = existingDim != null
                    ? existingDim.gameObject
                    : new GameObject("BackgroundDimOverlay", typeof(SpriteRenderer));
                dimObj.transform.SetParent(backgroundRoot.transform, false);
                dimObj.transform.position = new Vector3(0f, 0f, 1.5f);

                dimRenderer = dimObj.GetComponent<SpriteRenderer>();
                dimRenderer.sortingOrder = DimSortingOrder;
            }

            if (runtimeDimSprite == null)
            {
                runtimeDimTexture = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
                runtimeDimTexture.SetPixel(0, 0, Color.white);
                runtimeDimTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

                runtimeDimSprite = Sprite.Create(
                    runtimeDimTexture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    1f);
                dimRenderer.sprite = runtimeDimSprite;
                dimRenderer.color = new Color(0f, 0f, 0f, currentDimAlpha);
            }
        }

#if UNITY_EDITOR
        private void ResolveEditorFallbackSprite()
        {
            if (defaultBackgroundSprite != null)
            {
                return;
            }

            defaultBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/menu-background.jpg")
                ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/OsuResources/Backgrounds/menu-background-1.jpg");
        }
#endif

        private void ApplyFallbackBackground()
        {
            if (defaultBackgroundSprite != null)
            {
                ReleaseRuntimeBackground();
                backgroundRenderer.sprite = defaultBackgroundSprite;
                backgroundRenderer.color = Color.white;
                return;
            }

            ApplyProceduralFallbackBackground();
        }

        private void ApplyProceduralFallbackBackground()
        {
            const int width = 256;
            const int height = 144;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[width * height];
            Color centerColor = new Color(0.11f, 0.14f, 0.24f, 1f);
            Color edgeColor = new Color(0.03f, 0.04f, 0.08f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((float)y / (height - 1)) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((float)x / (width - 1)) * 2f - 1f;
                    float dist = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.85f);
                    pixels[y * width + x] = Color.Lerp(centerColor, edgeColor, dist);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f);

            ReleaseRuntimeBackground();
            runtimeBgTexture = tex;
            runtimeBgSprite = sprite;
            backgroundRenderer.sprite = sprite;
            backgroundRenderer.color = Color.white;
        }

        private void ReleaseRuntimeBackground()
        {
            if (backgroundRenderer != null)
            {
                backgroundRenderer.sprite = null;
            }

            if (runtimeBgSprite != null)
            {
                Destroy(runtimeBgSprite);
                runtimeBgSprite = null;
            }

            if (runtimeBgTexture != null)
            {
                Destroy(runtimeBgTexture);
                runtimeBgTexture = null;
            }
        }

        private void UpdateDimAlpha()
        {
            if (dimRenderer == null)
            {
                return;
            }

            bool isPlaying = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            float targetAlpha = isPlaying ? gameplayDimAlpha : menuDimAlpha;
            float t = 1f - Mathf.Exp(-dimTransitionSpeed * Time.unscaledDeltaTime);
            currentDimAlpha = Mathf.Lerp(currentDimAlpha, targetAlpha, t);
            dimRenderer.color = new Color(0f, 0f, 0f, currentDimAlpha);
        }

        private void FitToCamera(bool force)
        {
            if (mainCamera == null || backgroundRenderer == null || dimRenderer == null)
            {
                return;
            }

            float camHeight = mainCamera.orthographicSize * 2f;
            float camAspect = mainCamera.aspect;
            Vector3 camPos = mainCamera.transform.position;

            if (!force &&
                Mathf.Abs(camHeight - lastCamHeight) < 0.001f &&
                Mathf.Abs(camAspect - lastCamAspect) < 0.001f &&
                (camPos - lastCamPos).sqrMagnitude < 0.0001f)
            {
                return;
            }

            lastCamHeight = camHeight;
            lastCamAspect = camAspect;
            lastCamPos = camPos;

            float camWidth = camHeight * camAspect;

            dimRenderer.transform.position = new Vector3(camPos.x, camPos.y, 1.5f);
            dimRenderer.transform.localScale = new Vector3(camWidth + 0.5f, camHeight + 0.5f, 1f);

            if (backgroundRenderer.sprite != null)
            {
                Vector2 spriteSize = backgroundRenderer.sprite.bounds.size;
                if (spriteSize.x > 0.001f && spriteSize.y > 0.001f)
                {
                    float scale = Mathf.Max(camWidth / spriteSize.x, camHeight / spriteSize.y);
                    backgroundRenderer.transform.position = new Vector3(camPos.x, camPos.y, 2f);
                    backgroundRenderer.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }
    }
}
