using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengelola dua mode kursor: panah osu! pada Main Menu/Result dan titik bercahaya dengan trail saat Playing.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(TrailRenderer))]
    public class CursorTrailController : MonoBehaviour
    {
        [Header("Gameplay Cursor (Glowing Dot)")]
        [SerializeField] private float baseScale = 0.34f;
        [SerializeField] private float tapScaleMultiplier = 1.25f;
        [SerializeField] private float scaleReturnSpeed = 16f;
        [SerializeField] private bool hideSystemCursorWhenPlaying = true;
        [SerializeField] private Texture2D trailTexture;
        [SerializeField] private Sprite gameplayGlowSprite;
        [SerializeField] private Color gameplayGlowColor = new Color(0.35f, 0.92f, 1f, 0.85f);
        [SerializeField] private float gameplayGlowScale = 1.35f;

        [Header("Menu Cursor (osu! Arrow)")]
        [SerializeField] private Sprite menuCursorSprite;
        [SerializeField] private float menuCursorHeight = 48f;
        [SerializeField] private Vector2 menuCursorPivot = new Vector2(0.06f, 0.95f);
        [SerializeField] private float menuCursorPressedScale = 0.9f;
        [SerializeField] private bool hideSystemCursorInMenu = true;

        private SpriteRenderer cursorRenderer;
        private SpriteRenderer glowRenderer;
        private TrailRenderer trailRenderer;
        private Material runtimeTrailMaterial;
        private GameObject menuCursorCanvasObj;
        private RectTransform menuCursorRect;
        private Image menuCursorImage;
        private GameManager gameManager;
        private Camera mainCamera;
        private float currentScaleMultiplier = 1f;
        private float currentMenuScale = 1f;
        private float userCursorScaleMultiplier = 1f;
        private float baseTrailWidthMultiplier = -1f;
        private bool wasPlaying;
        private bool hasApplicationFocus = true;

        public float UserCursorScaleMultiplier => userCursorScaleMultiplier;

        /// <summary>
        /// Mengatur pengali ukuran kursor sesuai preferensi pemain (0.6x sampai 1.8x).
        /// </summary>
        public void SetCursorScaleMultiplier(float multiplier)
        {
            userCursorScaleMultiplier = Mathf.Clamp(multiplier, 0.6f, 1.8f);
            if (trailRenderer != null && baseTrailWidthMultiplier > 0f)
            {
                trailRenderer.widthMultiplier = baseTrailWidthMultiplier * userCursorScaleMultiplier;
            }
        }

        /// <summary>
        /// Menyiapkan komponen gameplay cursor, tekstur trail, aura glow, dan overlay menu cursor.
        /// </summary>
        private void Awake()
        {
            cursorRenderer = GetComponent<SpriteRenderer>();
            trailRenderer = GetComponent<TrailRenderer>();
            baseTrailWidthMultiplier = trailRenderer != null ? trailRenderer.widthMultiplier : -1f;

            if (trailTexture != null && trailRenderer != null && trailRenderer.sharedMaterial != null)
            {
                runtimeTrailMaterial = new Material(trailRenderer.sharedMaterial);
                runtimeTrailMaterial.mainTexture = trailTexture;
                trailRenderer.material = runtimeTrailMaterial;
            }

            EnsureGameplayGlow();
            EnsureMenuCursorOverlay();
        }

        private void OnDestroy()
        {
            Cursor.visible = true;

            if (runtimeTrailMaterial != null)
            {
                Destroy(runtimeTrailMaterial);
                runtimeTrailMaterial = null;
            }

            if (menuCursorCanvasObj != null)
            {
                Destroy(menuCursorCanvasObj);
                menuCursorCanvasObj = null;
                menuCursorRect = null;
                menuCursorImage = null;
            }
        }

        /// <summary>
        /// Mengambil referensi kamera utama dan GameManager serta mengaktifkan mode kursor awal.
        /// </summary>
        private void Start()
        {
            mainCamera = Camera.main;
            gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            wasPlaying = IsPlayingState();
            ApplyCursorMode(wasPlaying);
        }

        /// <summary>
        /// Memastikan kursor OS kembali terlihat dan overlay menu disembunyikan saat komponen dinonaktifkan.
        /// </summary>
        private void OnDisable()
        {
            Cursor.visible = true;
            if (menuCursorCanvasObj != null)
            {
                menuCursorCanvasObj.SetActive(false);
            }
        }

        /// <summary>
        /// Menjaga visibilitas kursor OS saat jendela aplikasi kehilangan atau memperoleh fokus.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            hasApplicationFocus = hasFocus;
            if (!hasFocus)
            {
                Cursor.visible = true;
            }
            else
            {
                ApplySystemCursorVisibility(IsPlayingState());
            }
        }

        /// <summary>
        /// Memperbarui mode kursor, posisi pointer, dan animasi skala sesuai GameState aktif.
        /// </summary>
        private void Update()
        {
            bool isPlaying = IsPlayingState();
            if (isPlaying != wasPlaying)
            {
                wasPlaying = isPlaying;
                ApplyCursorMode(isPlaying);
            }

            if (isPlaying)
            {
                UpdateGameplayCursorPosition();
                UpdateGameplayCursorScale();
            }
            else
            {
                UpdateMenuCursor();
            }
        }

        /// <summary>
        /// Memeriksa apakah GameManager saat ini berada pada state Playing.
        /// </summary>
        private bool IsPlayingState()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            }

            return gameManager == null || gameManager.CurrentState == GameState.Playing;
        }

        /// <summary>
        /// Mengalihkan visual antara kursor titik bercahaya (gameplay) dan kursor panah osu! (menu/result).
        /// </summary>
        private void ApplyCursorMode(bool isPlaying)
        {
            if (cursorRenderer != null)
            {
                cursorRenderer.enabled = isPlaying;
            }

            if (glowRenderer != null)
            {
                glowRenderer.enabled = isPlaying && gameplayGlowSprite != null;
            }

            if (trailRenderer != null)
            {
                trailRenderer.emitting = isPlaying;
                trailRenderer.Clear();
            }

            if (menuCursorCanvasObj != null)
            {
                menuCursorCanvasObj.SetActive(!isPlaying && menuCursorSprite != null);
            }

            if (isPlaying)
            {
                currentScaleMultiplier = 1f;
                UpdateGameplayCursorPosition();
                if (trailRenderer != null)
                {
                    trailRenderer.Clear();
                }
            }
            else
            {
                currentMenuScale = 1f;
                UpdateMenuCursor();
            }

            ApplySystemCursorVisibility(isPlaying);
        }

        /// <summary>
        /// Menyembunyikan atau menampilkan kursor OS sesuai mode aktif dan status fokus aplikasi.
        /// </summary>
        private void ApplySystemCursorVisibility(bool isPlaying)
        {
            if (!hasApplicationFocus)
            {
                Cursor.visible = true;
                return;
            }

            if (isPlaying)
            {
                Cursor.visible = !hideSystemCursorWhenPlaying;
            }
            else
            {
                bool hasCustomMenuCursor = menuCursorSprite != null && menuCursorCanvasObj != null;
                Cursor.visible = !(hideSystemCursorInMenu && hasCustomMenuCursor);
            }
        }

        /// <summary>
        /// Menyiapkan child SpriteRenderer aura glow di belakang titik kursor gameplay.
        /// </summary>
        private void EnsureGameplayGlow()
        {
            if (gameplayGlowSprite == null)
            {
                return;
            }

            Transform existingGlow = transform.Find("CursorGlow");
            GameObject glowObj = existingGlow != null
                ? existingGlow.gameObject
                : new GameObject("CursorGlow", typeof(SpriteRenderer));

            if (existingGlow == null)
            {
                glowObj.transform.SetParent(transform, false);
            }

            glowObj.transform.localPosition = Vector3.zero;
            glowObj.transform.localScale = Vector3.one * gameplayGlowScale;

            glowRenderer = glowObj.GetComponent<SpriteRenderer>();
            if (glowRenderer == null)
            {
                glowRenderer = glowObj.AddComponent<SpriteRenderer>();
            }

            glowRenderer.sprite = gameplayGlowSprite;
            glowRenderer.color = gameplayGlowColor;
            glowRenderer.sortingOrder = cursorRenderer != null ? cursorRenderer.sortingOrder - 1 : 20;
        }

        /// <summary>
        /// Membuat ScreenSpaceOverlay Canvas paling atas (tanpa GraphicRaycaster) untuk kursor panah menu.
        /// </summary>
        private void EnsureMenuCursorOverlay()
        {
            if (menuCursorSprite == null || menuCursorCanvasObj != null)
            {
                return;
            }

            menuCursorCanvasObj = new GameObject("MenuCursorCanvas", typeof(RectTransform), typeof(Canvas));
            Canvas overlayCanvas = menuCursorCanvasObj.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 32760;
            overlayCanvas.pixelPerfect = false;

            GameObject cursorImageObj = new GameObject("MenuCursor", typeof(RectTransform), typeof(Image));
            cursorImageObj.transform.SetParent(menuCursorCanvasObj.transform, false);

            menuCursorRect = cursorImageObj.GetComponent<RectTransform>();
            menuCursorRect.anchorMin = Vector2.zero;
            menuCursorRect.anchorMax = Vector2.zero;
            menuCursorRect.pivot = menuCursorPivot;
            menuCursorRect.localScale = Vector3.one;

            menuCursorImage = cursorImageObj.GetComponent<Image>();
            menuCursorImage.sprite = menuCursorSprite;
            menuCursorImage.color = Color.white;
            menuCursorImage.raycastTarget = false;
            menuCursorImage.preserveAspect = false;

            menuCursorCanvasObj.SetActive(false);
        }

        /// <summary>
        /// Memindahkan titik kursor gameplay ke posisi pointer mouse dalam ruang world 2D.
        /// </summary>
        private void UpdateGameplayCursorPosition()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return;
                }
            }

            if (GameplayInput.TryGetPointerWorldPosition(mainCamera, 0f, out Vector3 worldPos))
            {
                transform.position = worldPos;
            }
        }

        /// <summary>
        /// Menganimasikan skala titik kursor gameplay saat tombol tap atau hold ditekan.
        /// </summary>
        private void UpdateGameplayCursorScale()
        {
            if (GameplayInput.IsHoldPressed())
            {
                currentScaleMultiplier = tapScaleMultiplier;
            }
            else
            {
                currentScaleMultiplier = Mathf.Lerp(
                    currentScaleMultiplier,
                    1f,
                    1f - Mathf.Exp(-scaleReturnSpeed * Time.unscaledDeltaTime));
            }

            transform.localScale = Vector3.one * (baseScale * userCursorScaleMultiplier * currentScaleMultiplier);
        }

        /// <summary>
        /// Memperbarui posisi, ukuran proporsional, dan animasi klik kursor panah pada Main Menu dan Result.
        /// </summary>
        private void UpdateMenuCursor()
        {
            if (menuCursorRect == null || menuCursorSprite == null)
            {
                return;
            }

            float uiScale = Mathf.Clamp(Screen.height / 1080f, 0.5f, 2f);
            float aspect = menuCursorSprite.rect.width / Mathf.Max(1f, menuCursorSprite.rect.height);
            float menuScaleFactor = Mathf.Lerp(1f, userCursorScaleMultiplier, 0.5f);
            float heightPx = menuCursorHeight * menuScaleFactor * uiScale;
            menuCursorRect.sizeDelta = new Vector2(heightPx * aspect, heightPx);

            Vector2 screenPos = GameplayInput.GetPointerScreenPosition();
            menuCursorRect.position = new Vector3(screenPos.x, screenPos.y, 0f);

            float targetScale = IsMenuMousePressed() ? menuCursorPressedScale : 1f;
            float t = 1f - Mathf.Exp(-scaleReturnSpeed * Time.unscaledDeltaTime);
            currentMenuScale = Mathf.Lerp(currentMenuScale, targetScale, t);
            menuCursorRect.localScale = Vector3.one * currentMenuScale;
        }

        /// <summary>
        /// Mengecek apakah tombol kiri mouse sedang ditekan untuk feedback klik pada kursor menu.
        /// </summary>
        private static bool IsMenuMousePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButton(0))
            {
                return true;
            }
#endif
            return false;
        }
    }
}
