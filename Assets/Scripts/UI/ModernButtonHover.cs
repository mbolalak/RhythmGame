using OsuLowBudget.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OsuLowBudget.UI
{
    /// <summary>
    /// Memberikan animasi scale, pergeseran horizontal halus, dan optional audio saat tombol UI di-hover atau ditekan.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ModernButtonHover : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [Header("Animation")]
        [SerializeField] private float hoverScale = 1.06f;
        [SerializeField] private float pressedScale = 0.96f;
        [SerializeField] private float hoverOffsetX = 18f;
        [SerializeField] private float transitionSpeed = 14f;

        [Header("Optional Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip clickClip;

        private const float HoverSfxCooldown = 0.06f;

        private RectTransform rectTransform;
        private RectTransform visualRect;
        private Button selectableButton;
        private bool isHovered;
        private bool isPressed;
        private float lastHoverSfxTime = -10f;

        /// <summary>
        /// Mengambil komponen RectTransform dan Button serta menyiapkan visual proxy terpisah dari hitbox.
        /// </summary>
        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            selectableButton = GetComponent<Button>();
            EnsureVisualProxy();
        }

        /// <summary>
        /// Mengatur ulang status hover saat tombol aktif kembali.
        /// </summary>
        private void OnEnable()
        {
            EnsureVisualProxy();
            isHovered = false;
            isPressed = false;
            ResetVisualTransform();
        }

        /// <summary>
        /// Mengembalikan skala dan posisi visual tombol ke kondisi normal saat dinonaktifkan.
        /// </summary>
        private void OnDisable()
        {
            isHovered = false;
            isPressed = false;
            ResetVisualTransform();
        }

        /// <summary>
        /// Menginterpolasi skala dan posisi horizontal pada child visual dengan unscaledDeltaTime.
        /// </summary>
        private void Update()
        {
            if (visualRect == null)
            {
                return;
            }

            bool interactable = selectableButton == null || selectableButton.IsInteractable();
            float targetScaleFactor = 1f;
            float targetOffsetX = 0f;

            if (interactable)
            {
                if (isPressed)
                {
                    targetScaleFactor = pressedScale;
                    targetOffsetX = hoverOffsetX * 0.5f;
                }
                else if (isHovered)
                {
                    targetScaleFactor = hoverScale;
                    targetOffsetX = hoverOffsetX;
                }
            }

            float t = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
            visualRect.localScale = Vector3.Lerp(visualRect.localScale, Vector3.one * targetScaleFactor, t);

            Vector2 targetPosition = new Vector2(targetOffsetX, 0f);
            visualRect.anchoredPosition = Vector2.Lerp(visualRect.anchoredPosition, targetPosition, t);
        }

        /// <summary>
        /// Memicu animasi dan suara hover ketika kursor masuk ke area tombol.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectableButton != null && !selectableButton.IsInteractable())
            {
                return;
            }

            if (isHovered)
            {
                return;
            }

            isHovered = true;
            if (Time.unscaledTime - lastHoverSfxTime < HoverSfxCooldown)
            {
                return;
            }

            lastHoverSfxTime = Time.unscaledTime;
            if (hoverClip != null)
            {
                if (sfxSource != null)
                {
                    PlayOptionalClip(hoverClip);
                }
                else if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayHitSound(hoverClip, 0.55f);
                }
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUiHoverSound();
            }
        }

        /// <summary>
        /// Mengakhiri status hover ketika kursor keluar dari area tombol.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            isPressed = false;
        }

        /// <summary>
        /// Memicu animasi tekan saat tombol mouse ditekan di atas tombol.
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectableButton != null && !selectableButton.IsInteractable())
            {
                return;
            }

            isPressed = true;
            if (clickClip != null)
            {
                if (sfxSource != null)
                {
                    PlayOptionalClip(clickClip);
                }
                else if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayHitSound(clickClip, 0.8f);
                }
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUiClickSound();
            }
        }

        /// <summary>
        /// Mengembalikan kondisi tekan setelah tombol mouse dilepas.
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
        }

        /// <summary>
        /// Mengaktifkan efek hover ketika tombol dipilih via navigasi keyboard atau gamepad.
        /// </summary>
        public void OnSelect(BaseEventData eventData)
        {
            if (selectableButton != null && !selectableButton.IsInteractable())
            {
                return;
            }

            isHovered = true;
        }

        /// <summary>
        /// Mematikan efek hover ketika tombol kehilangan fokus seleksi.
        /// </summary>
        public void OnDeselect(BaseEventData eventData)
        {
            isHovered = false;
            isPressed = false;
        }

        /// <summary>
        /// Mengatur clip hover dan klik khusus untuk tombol UI tertentu (misalnya tombol Pause).
        /// </summary>
        public void ConfigureAudioOverrides(AudioClip customHoverClip, AudioClip customClickClip)
        {
            hoverClip = customHoverClip;
            clickClip = customClickClip;
        }

        /// <summary>
        /// Menyesuaikan parameter animasi skala dan offset horizontal tombol saat hover/tekan.
        /// </summary>
        public void ConfigureHoverAnimation(float scale, float pressed, float offsetX)
        {
            hoverScale = scale;
            pressedScale = pressed;
            hoverOffsetX = offsetX;
        }

        /// <summary>
        /// Memisahkan hitbox statis (root) dari visual yang dianimasikan agar tidak bentrok dengan LayoutGroup atau raycast tepi.
        /// </summary>
        private void EnsureVisualProxy()
        {
            if (visualRect != null || rectTransform == null)
            {
                return;
            }

            int originalChildCount = transform.childCount;
            Transform[] existingChildren = originalChildCount > 0 ? new Transform[originalChildCount] : null;
            for (int i = 0; i < originalChildCount; i++)
            {
                existingChildren[i] = transform.GetChild(i);
            }

            GameObject visualObj = new GameObject("ButtonVisual", typeof(RectTransform));
            visualObj.transform.SetParent(transform, false);

            visualRect = visualObj.GetComponent<RectTransform>();
            visualRect.anchorMin = Vector2.zero;
            visualRect.anchorMax = Vector2.one;
            visualRect.offsetMin = Vector2.zero;
            visualRect.offsetMax = Vector2.zero;
            visualRect.pivot = rectTransform.pivot;
            visualRect.localScale = Vector3.one;
            visualRect.anchoredPosition = Vector2.zero;

            if (existingChildren != null)
            {
                for (int i = 0; i < existingChildren.Length; i++)
                {
                    if (existingChildren[i] != null)
                    {
                        existingChildren[i].SetParent(visualRect, false);
                    }
                }
            }

            Image rootImage = GetComponent<Image>();
            if (rootImage != null)
            {
                Image visualImage = visualObj.AddComponent<Image>();
                visualImage.sprite = rootImage.sprite;
                visualImage.color = rootImage.color;
                visualImage.material = rootImage.material;
                visualImage.type = rootImage.type;
                visualImage.preserveAspect = rootImage.preserveAspect;
                visualImage.fillCenter = rootImage.fillCenter;
                visualImage.fillMethod = rootImage.fillMethod;
                visualImage.fillAmount = rootImage.fillAmount;
                visualImage.fillClockwise = rootImage.fillClockwise;
                visualImage.fillOrigin = rootImage.fillOrigin;
                visualImage.useSpriteMesh = rootImage.useSpriteMesh;
                visualImage.pixelsPerUnitMultiplier = rootImage.pixelsPerUnitMultiplier;
                visualImage.maskable = rootImage.maskable;
                visualImage.raycastTarget = false;

                if (selectableButton != null && selectableButton.targetGraphic == rootImage)
                {
                    selectableButton.targetGraphic = visualImage;
                }

                rootImage.sprite = null;
                rootImage.color = new Color(1f, 1f, 1f, 0f);
                rootImage.raycastTarget = true;
                if (rootImage.canvasRenderer != null)
                {
                    rootImage.canvasRenderer.cullTransparentMesh = false;
                }
            }

            visualRect.SetAsFirstSibling();
        }

        /// <summary>
        /// Mengembalikan skala dan posisi child visual ke kondisi awal.
        /// </summary>
        private void ResetVisualTransform()
        {
            if (visualRect != null)
            {
                visualRect.localScale = Vector3.one;
                visualRect.anchoredPosition = Vector2.zero;
            }
        }

        /// <summary>
        /// Memutar AudioClip opsional tanpa error jika AudioSource atau clip tidak di-assign.
        /// </summary>
        private void PlayOptionalClip(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
