using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menampilkan pop-up sprite judgment (Perfect/Great/Good/Miss) di posisi world note dengan animasi pop dan fade-out.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class JudgmentPopup : MonoBehaviour
    {
        [Header("Animation Settings")]
        [SerializeField] private float lifetime = 0.5f;
        [SerializeField] private float popDuration = 0.1f;
        [SerializeField] private float startScale = 0.7f;
        [SerializeField] private float peakScale = 1.15f;
        [SerializeField] private float endScale = 0.95f;
        [SerializeField] private float floatUpSpeed = 0.45f;

        private SpriteRenderer spriteRenderer;
        private float elapsed;
        private Color baseColor = Color.white;
        private Vector3 initialScale = Vector3.one;

        /// <summary>
        /// Mengambil komponen SpriteRenderer pada objek pop-up.
        /// </summary>
        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Menginisialisasi sprite judgment, warna, dan kemiringan khusus untuk Miss.
        /// </summary>
        public void Initialize(Sprite sprite, JudgmentType judgment)
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (sprite == null)
            {
                Destroy(gameObject);
                return;
            }

            spriteRenderer.sprite = sprite;
            baseColor = judgment == JudgmentType.Miss
                ? new Color(1f, 0.75f, 0.75f, 1f)
                : Color.white;
            spriteRenderer.color = baseColor;

            if (judgment == JudgmentType.Miss)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-10f, 10f));
            }

            initialScale = transform.localScale;
            transform.localScale = initialScale * startScale;
        }

        /// <summary>
        /// Menganimasikan skala pop-in, pergeseran vertikal, dan transparansi hingga objek dihancurkan.
        /// </summary>
        private void Update()
        {
            elapsed += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, lifetime));

            float scaleMultiplier;
            if (elapsed <= popDuration)
            {
                float popProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, popDuration));
                scaleMultiplier = Mathf.Lerp(startScale, peakScale, popProgress);
            }
            else
            {
                float settleProgress = Mathf.Clamp01((elapsed - popDuration) / Mathf.Max(0.01f, lifetime - popDuration));
                scaleMultiplier = Mathf.Lerp(peakScale, endScale, settleProgress);
            }

            transform.localScale = initialScale * scaleMultiplier;
            transform.position += Vector3.up * (floatUpSpeed * Time.deltaTime);

            if (spriteRenderer != null)
            {
                float alpha = normalizedTime < 0.45f
                    ? 1f
                    : 1f - Mathf.Clamp01((normalizedTime - 0.45f) / 0.55f);

                Color color = baseColor;
                color.a = alpha;
                spriteRenderer.color = color;
            }

            if (elapsed >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
