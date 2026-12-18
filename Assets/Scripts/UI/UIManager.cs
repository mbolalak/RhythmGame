using System.Collections.Generic;
using OsuLowBudget.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengelola panel MainMenu, Song Select, HUD (+ HP Bar & Countdown), Pause, Fail, dan Result skin.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private struct SnowFlakeEntry
        {
            public RectTransform rect;
            public Image image;
            public float xNorm;
            public float yNorm;
            public float speed;
            public float driftFreq;
            public float driftAmp;
            public float spinSpeed;
            public float baseAlpha;
        }

        private struct SongEntryUi
        {
            public string beatmapRelativePath;
            public Image cardImage;
            public TextMeshProUGUI statusText;
        }

        private struct KeyOverlaySlot
        {
            public RectTransform rect;
            public Image bgImage;
            public TextMeshProUGUI countText;
            public int count;
            public Color idleColor;
            public Color activeColor;
        }

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject resultPanel;

        [Header("HUD Texts")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text accuracyText;

        [Header("Result Texts")]
        [SerializeField] private TMP_Text resultScoreText;
        [SerializeField] private TMP_Text resultMaxComboText;
        [SerializeField] private TMP_Text resultAccuracyText;
        [SerializeField] private TMP_Text resultGradeText;
        [SerializeField] private TMP_Text resultJudgmentsText;

        [Header("Result Skin UI")]
        [SerializeField] private Sprite rankingPanelSprite;
        [SerializeField] private Sprite gradeXSprite;
        [SerializeField] private Sprite gradeSSprite;
        [SerializeField] private Sprite gradeASprite;
        [SerializeField] private Sprite gradeBSprite;
        [SerializeField] private Sprite gradeCSprite;
        [SerializeField] private Sprite gradeDSprite;
        [SerializeField] private Sprite rankingPerfectSprite;
        [SerializeField] private Sprite rankingRetrySprite;
        [SerializeField] private AudioClip applauseSound;

        [Header("Pause & Fail Skin UI")]
        [SerializeField] private Sprite pauseOverlaySprite;
        [SerializeField] private Sprite failBackgroundSprite;
        [SerializeField] private AudioClip pauseHoverSound;
        [SerializeField] private AudioClip pauseContinueClickSound;
        [SerializeField] private AudioClip pauseRetryClickSound;
        [SerializeField] private AudioClip pauseBackClickSound;

        [Header("Main Menu & Countdown Skin UI")]
        [SerializeField] private Sprite menuSnowSprite;
        [SerializeField] private Sprite count3Sprite;
        [SerializeField] private Sprite count2Sprite;
        [SerializeField] private Sprite count1Sprite;
        [SerializeField] private Sprite goSprite;
        [SerializeField] private AudioClip count3Sound;
        [SerializeField] private AudioClip count2Sound;
        [SerializeField] private AudioClip count1Sound;
        [SerializeField] private AudioClip goSound;

        [Header("Song Select & HUD Skin UI")]
        [SerializeField] private Sprite songSelectTopSprite;
        [SerializeField] private Sprite songSelectBottomSprite;
        [SerializeField] private Sprite songCardBgSprite;
        [SerializeField] private Sprite progressPieSprite;

        private GameObject pausePanel;
        private GameObject failPanel;
        private GameObject songSelectPanel;
        private GameObject settingsPanel;
        private GameObject menuSnowLayer;
        private readonly List<SnowFlakeEntry> snowFlakes = new List<SnowFlakeEntry>();
        private readonly List<SongEntryUi> songEntryUis = new List<SongEntryUi>();
        private string selectedBeatmapPath;

        private GameObject keyOverlayRoot;
        private KeyOverlaySlot k1Slot;
        private KeyOverlaySlot k2Slot;
        private KeyOverlaySlot m1Slot;

        private int lastDisplayedCombo;
        private float comboBounceScale = 1f;

        private GameObject progressPieRoot;
        private Image progressPieFill;
        private TextMeshProUGUI progressTimeText;

        private Slider bgmVolumeSlider;
        private TextMeshProUGUI bgmVolumeValueText;
        private Slider sfxVolumeSlider;
        private TextMeshProUGUI sfxVolumeValueText;
        private Slider bgDimSlider;
        private TextMeshProUGUI bgDimValueText;
        private Slider audioOffsetSlider;
        private TextMeshProUGUI audioOffsetValueText;
        private Slider cursorScaleSlider;
        private TextMeshProUGUI cursorScaleValueText;
        private Image noFailToggleBg;
        private TextMeshProUGUI noFailToggleText;
        private bool isSyncingSettingsUi;
        private bool isQuitting;

        private bool resultVisualsEnhanced;
        private Image resultGradeBadgeImage;
        private RectTransform resultGradeBadgeRect;
        private Image resultPerfectBadgeImage;
        private bool isAnimatingResultBadge;
        private float resultAnimElapsed;

        private RectTransform healthFillRect;
        private Image healthFillImage;
        private float targetHealthNormalized = 1f;
        private float displayedHealthNormalized = 1f;

        private Image countdownImage;
        private RectTransform countdownRect;
        private float countdownGoTimeMs;
        private int countdownStage = -1;
        private bool countdownActive;

        private void Awake()
        {
#if UNITY_EDITOR
            ResolveMissingSkinAssetsInEditor();
#endif
        }

        private void Start()
        {
            WireMainMenuButtons();
            EnsureMenuSnow();
        }

        private void Update()
        {
            UpdateMenuSnow();
            UpdateHealthBarVisual();
            UpdateComboBounce();
            UpdateKeyOverlay();
            UpdateProgressPie();
            UpdateResultBadgeAnimation();
            UpdateCountdown();
        }

        /// <summary>
        /// Menampilkan MainMenuPanel dan menyembunyikan panel gameplay/result.
        /// </summary>
        public void ShowMainMenu()
        {
            EnsureMenuSnow();
            SetActivePanel(mainMenu: true, hud: false, result: false, pause: false, fail: false);
        }

        /// <summary>
        /// Menampilkan HUDPanel saat bermain dan menyembunyikan panel lainnya.
        /// </summary>
        public void ShowHUD()
        {
            SetSongSelectVisible(false);
            SetSettingsVisible(false);
            SetActivePanel(mainMenu: false, hud: true, result: false, pause: false, fail: false);
            EnsureHealthBar();
            EnsureCountdownOverlay();
            EnsureKeyOverlay();
            EnsureProgressPie();
        }

        /// <summary>
        /// Menampilkan Pause Menu saat permainan dijeda tanpa menutup HUD di latar belakang.
        /// </summary>
        public void ShowPause()
        {
            EnsurePausePanel();
            SetCountdownVisible(false);
            SetActivePanel(mainMenu: false, hud: true, result: false, pause: true, fail: false);
        }

        /// <summary>
        /// Menampilkan layar Fail saat HP habis di tengah lagu.
        /// </summary>
        public void ShowFail()
        {
            EnsureFailPanel();
            SetCountdownVisible(false);
            SetActivePanel(mainMenu: false, hud: false, result: false, pause: false, fail: true);
        }

        /// <summary>
        /// Memperbarui target pengisian HP bar (nilai 0..1) pada HUDPanel.
        /// </summary>
        public void UpdateHealth(float normalizedHealth)
        {
            targetHealthNormalized = Mathf.Clamp01(normalizedHealth);
        }

        /// <summary>
        /// Membuka atau menutup panel pilihan lagu di Main Menu.
        /// </summary>
        public void ToggleSongSelectPanel()
        {
            EnsureSongSelectPanel();
            if (songSelectPanel == null)
            {
                return;
            }

            bool nextState = !songSelectPanel.activeSelf;
            if (nextState)
            {
                SetSettingsVisible(false);
                RefreshSongSelectHighlight();
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMenuBackSound();
            }

            songSelectPanel.SetActive(nextState);
        }

        /// <summary>
        /// Membuka atau menutup panel Settings di Main Menu.
        /// </summary>
        public void ToggleSettingsPanel()
        {
            EnsureSettingsPanel();
            if (settingsPanel == null)
            {
                return;
            }

            bool nextState = !settingsPanel.activeSelf;
            if (nextState)
            {
                SetSongSelectVisible(false);
                SyncSettingsControlsFromRuntime();
            }
            else
            {
                PlayerPrefs.Save();
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayMenuBackSound();
                }
            }

            settingsPanel.SetActive(nextState);
        }

        /// <summary>
        /// Mereset statistik visual sesi HUD seperti Key Overlay, animasi combo, dan progress pie.
        /// </summary>
        public void ResetHudSessionEffects()
        {
            k1Slot.count = 0;
            k2Slot.count = 0;
            m1Slot.count = 0;
            UpdateKeyOverlaySlotCountText(k1Slot);
            UpdateKeyOverlaySlotCountText(k2Slot);
            UpdateKeyOverlaySlotCountText(m1Slot);

            lastDisplayedCombo = 0;
            comboBounceScale = 1f;
            if (comboText != null && comboText.rectTransform != null)
            {
                comboText.rectTransform.localScale = Vector3.one;
            }

            if (progressPieFill != null)
            {
                progressPieFill.fillAmount = 0f;
            }

            if (progressTimeText != null)
            {
                progressTimeText.text = "00:00 / 00:00";
            }
        }

        /// <summary>
        /// Mengatur ulang state animasi dan audio countdown terhadap waktu target GO! (dalam ms).
        /// </summary>
        public void ResetCountdown(float goTimeMs = 0f)
        {
            countdownGoTimeMs = goTimeMs;
            countdownStage = -1;
            countdownActive = true;
            SetCountdownVisible(false);
        }

        /// <summary>
        /// Menampilkan ResultPanel beserta ringkasan skor, max combo, akurasi, badge grade skin, dan applause.
        /// </summary>
        public void ShowResult(
            int score,
            int maxCombo,
            float accuracy,
            string grade,
            int perfectCount,
            int greatCount,
            int goodCount,
            int missCount)
        {
            EnhanceResultPanelVisuals();
            SetActivePanel(mainMenu: false, hud: false, result: true, pause: false, fail: false);

            if (resultScoreText != null)
            {
                resultScoreText.text = $"Score: {score:N0}";
            }

            if (resultMaxComboText != null)
            {
                resultMaxComboText.text = $"Max Combo: {maxCombo}x";
            }

            if (resultAccuracyText != null)
            {
                resultAccuracyText.text = $"Accuracy: {accuracy:F2}%";
            }

            UpdateResultGrade(grade);

            if (resultPerfectBadgeImage != null)
            {
                bool isFullCombo = missCount == 0 && (perfectCount + greatCount + goodCount) > 0;
                resultPerfectBadgeImage.gameObject.SetActive(isFullCombo && rankingPerfectSprite != null);
            }

            if (resultJudgmentsText != null)
            {
                resultJudgmentsText.text =
                    $"Perfect: {perfectCount}  |  Great: {greatCount}  |  Good: {goodCount}  |  Miss: {missCount}";
            }

            if (applauseSound != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHitSound(applauseSound, 0.8f);
            }
        }

        /// <summary>
        /// Memperbarui seluruh teks HUD (Score, Combo, dan Accuracy %) sekaligus.
        /// </summary>
        public void UpdateHUD(int score, int combo, float accuracy)
        {
            UpdateScore(score);
            UpdateCombo(combo);
            UpdateAccuracy(accuracy);
        }

        /// <summary>
        /// Memperbarui teks Score pada HUD.
        /// </summary>
        public void UpdateScore(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"Score: {score:N0}";
            }
        }

        /// <summary>
        /// Memperbarui teks Combo pada HUD serta memicu efek pantulan saat combo bertambah.
        /// </summary>
        public void UpdateCombo(int combo)
        {
            if (combo > lastDisplayedCombo && combo > 0)
            {
                comboBounceScale = 1.28f;
            }
            else if (combo == 0)
            {
                comboBounceScale = 1f;
            }

            lastDisplayedCombo = combo;

            if (comboText != null)
            {
                comboText.text = $"{combo}x";
                if (comboText.rectTransform != null)
                {
                    comboText.rectTransform.localScale = Vector3.one * comboBounceScale;
                }
            }
        }

        /// <summary>
        /// Memperbarui teks persentase Accuracy pada HUD.
        /// </summary>
        public void UpdateAccuracy(float accuracy)
        {
            if (accuracyText != null)
            {
                accuracyText.text = $"{accuracy:F2}%";
            }
        }

        /// <summary>
        /// Menampilkan badge grafis grade skin jika tersedia atau fallback ke teks Grade.
        /// </summary>
        public void UpdateResultGrade(string grade)
        {
            string normalizedGrade = string.IsNullOrEmpty(grade) ? "C" : grade.ToUpperInvariant();
            Sprite badgeSprite = GetGradeSprite(normalizedGrade);

            if (resultGradeBadgeImage != null && badgeSprite != null)
            {
                resultGradeBadgeImage.sprite = badgeSprite;
                resultGradeBadgeImage.gameObject.SetActive(true);
                resultAnimElapsed = 0f;
                isAnimatingResultBadge = true;
                if (resultGradeBadgeRect != null)
                {
                    resultGradeBadgeRect.localScale = Vector3.one * 1.35f;
                }

                Color c = resultGradeBadgeImage.color;
                c.a = 0f;
                resultGradeBadgeImage.color = c;

                if (resultGradeText != null)
                {
                    resultGradeText.gameObject.SetActive(false);
                }

                return;
            }

            if (resultGradeBadgeImage != null)
            {
                resultGradeBadgeImage.gameObject.SetActive(false);
            }

            if (resultGradeText != null)
            {
                resultGradeText.gameObject.SetActive(true);
                resultGradeText.text = normalizedGrade;
            }
        }

        private void SetActivePanel(bool mainMenu, bool hud, bool result, bool pause, bool fail)
        {
            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(mainMenu);
            }

            if (menuSnowLayer != null)
            {
                menuSnowLayer.SetActive(mainMenu && menuSnowSprite != null);
            }

            if (hudPanel != null)
            {
                hudPanel.SetActive(hud);
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(result);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(pause);
            }

            if (failPanel != null)
            {
                failPanel.SetActive(fail);
            }
        }

        private void SetSongSelectVisible(bool visible)
        {
            if (songSelectPanel != null)
            {
                songSelectPanel.SetActive(visible);
            }
        }

        private void SetSettingsVisible(bool visible)
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(visible);
            }
        }

        private Transform ResolveCanvasTransform()
        {
            Transform parent = mainMenuPanel != null
                ? mainMenuPanel.transform.parent
                : (resultPanel != null ? resultPanel.transform.parent : (hudPanel != null ? hudPanel.transform.parent : null));

            if (parent == null)
            {
                Canvas foundCanvas = FindAnyObjectByType<Canvas>();
                if (foundCanvas != null)
                {
                    parent = foundCanvas.transform;
                }
            }

            return parent;
        }

        private void WireMainMenuButtons()
        {
            if (mainMenuPanel == null)
            {
                return;
            }

            Transform selectTransform = mainMenuPanel.transform.Find("SelectSongButton");
            if (selectTransform != null && selectTransform.TryGetComponent(out Button selectButton))
            {
                selectButton.onClick.RemoveListener(ToggleSongSelectPanel);
                selectButton.onClick.AddListener(ToggleSongSelectPanel);
            }

            Transform optionsTransform = mainMenuPanel.transform.Find("OptionsButton");
            if (optionsTransform != null && optionsTransform.TryGetComponent(out Button optionsButton))
            {
                optionsButton.onClick.RemoveListener(ToggleSettingsPanel);
                optionsButton.onClick.AddListener(ToggleSettingsPanel);
            }

            Transform exitTransform = mainMenuPanel.transform.Find("ExitButton");
            if (exitTransform != null && exitTransform.TryGetComponent(out Button exitButton))
            {
                exitButton.onClick.RemoveListener(OnExitButtonClicked);
                exitButton.onClick.AddListener(OnExitButtonClicked);
                if (exitTransform.TryGetComponent(out ModernButtonHover exitHover) && AudioManager.Instance != null)
                {
                    exitHover.ConfigureAudioOverrides(null, AudioManager.Instance.SeeyaClip);
                }
            }
        }

        private void OnExitButtonClicked()
        {
            if (isQuitting)
            {
                return;
            }

            isQuitting = true;
            StartCoroutine(QuitGameCoroutine());
        }

        private System.Collections.IEnumerator QuitGameCoroutine()
        {
            PlayerPrefs.Save();
            yield return new WaitForSecondsRealtime(0.28f);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnsureMenuSnow()
        {
            if (menuSnowLayer != null || menuSnowSprite == null)
            {
                return;
            }

            Transform canvasTransform = ResolveCanvasTransform();
            if (canvasTransform == null)
            {
                return;
            }

            menuSnowLayer = new GameObject("MenuSnowLayer", typeof(RectTransform));
            menuSnowLayer.transform.SetParent(canvasTransform, false);
            menuSnowLayer.transform.SetAsFirstSibling();

            RectTransform layerRect = menuSnowLayer.GetComponent<RectTransform>();
            layerRect.anchorMin = Vector2.zero;
            layerRect.anchorMax = Vector2.one;
            layerRect.offsetMin = Vector2.zero;
            layerRect.offsetMax = Vector2.zero;

            snowFlakes.Clear();
            const int flakeCount = 28;
            for (int i = 0; i < flakeCount; i++)
            {
                GameObject flakeObj = new GameObject($"Snow_{i}", typeof(RectTransform), typeof(Image));
                flakeObj.transform.SetParent(menuSnowLayer.transform, false);

                float xNorm = Random.value;
                float yNorm = Random.value;
                float size = Random.Range(14f, 34f);

                RectTransform rect = flakeObj.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(xNorm, yNorm);
                rect.anchorMax = new Vector2(xNorm, yNorm);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(size, size);

                Image img = flakeObj.GetComponent<Image>();
                img.sprite = menuSnowSprite;
                img.raycastTarget = false;
                float alpha = Random.Range(0.22f, 0.65f);
                img.color = new Color(0.85f, 0.95f, 1f, alpha);

                snowFlakes.Add(new SnowFlakeEntry
                {
                    rect = rect,
                    image = img,
                    xNorm = xNorm,
                    yNorm = yNorm,
                    speed = Random.Range(0.03f, 0.08f),
                    driftFreq = Random.Range(0.8f, 2.2f),
                    driftAmp = Random.Range(0.008f, 0.025f),
                    spinSpeed = Random.Range(-35f, 35f),
                    baseAlpha = alpha
                });
            }

            bool showMenu = mainMenuPanel != null && mainMenuPanel.activeSelf;
            menuSnowLayer.SetActive(showMenu);
        }

        private void UpdateMenuSnow()
        {
            if (menuSnowLayer == null || !menuSnowLayer.activeSelf)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            for (int i = 0; i < snowFlakes.Count; i++)
            {
                SnowFlakeEntry entry = snowFlakes[i];
                if (entry.rect == null)
                {
                    continue;
                }

                entry.yNorm -= entry.speed * dt;
                if (entry.yNorm < -0.05f)
                {
                    entry.yNorm = 1.05f;
                    entry.xNorm = Random.value;
                }

                float xPos = entry.xNorm + Mathf.Sin(t * entry.driftFreq + i) * entry.driftAmp;
                Vector2 anchor = new Vector2(xPos, entry.yNorm);
                entry.rect.anchorMin = anchor;
                entry.rect.anchorMax = anchor;
                entry.rect.Rotate(0f, 0f, entry.spinSpeed * dt);
                snowFlakes[i] = entry;
            }
        }

        private void EnsureHealthBar()
        {
            if (healthFillRect != null || hudPanel == null)
            {
                return;
            }

            GameObject barObj = new GameObject("HealthBar", typeof(RectTransform), typeof(Image));
            barObj.transform.SetParent(hudPanel.transform, false);

            RectTransform barRect = barObj.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(48f, -42f);
            barRect.sizeDelta = new Vector2(420f, 24f);

            Image frameImg = barObj.GetComponent<Image>();
            frameImg.color = new Color(0.05f, 0.09f, 0.17f, 0.85f);
            frameImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(barObj.transform, false);

            healthFillRect = fillObj.GetComponent<RectTransform>();
            healthFillRect.anchorMin = new Vector2(0f, 0f);
            healthFillRect.anchorMax = new Vector2(1f, 1f);
            healthFillRect.offsetMin = new Vector2(3f, 3f);
            healthFillRect.offsetMax = new Vector2(-3f, -3f);

            healthFillImage = fillObj.GetComponent<Image>();
            healthFillImage.color = new Color(0.18f, 0.86f, 1f, 1f);
            healthFillImage.raycastTarget = false;

            GameObject labelObj = new GameObject("HpLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(barObj.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(10f, 0f);
            labelRect.sizeDelta = new Vector2(80f, 24f);

            TextMeshProUGUI hpTmp = labelObj.GetComponent<TextMeshProUGUI>();
            hpTmp.text = "HP";
            hpTmp.fontSize = 15f;
            hpTmp.fontStyle = FontStyles.Bold;
            hpTmp.alignment = TextAlignmentOptions.Left;
            hpTmp.color = Color.white;
            hpTmp.raycastTarget = false;
        }

        private void UpdateHealthBarVisual()
        {
            if (healthFillRect == null || healthFillImage == null || hudPanel == null || !hudPanel.activeSelf)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            displayedHealthNormalized = Mathf.Lerp(displayedHealthNormalized, targetHealthNormalized, t);
            healthFillRect.anchorMax = new Vector2(Mathf.Clamp01(displayedHealthNormalized), 1f);

            Color barColor;
            if (displayedHealthNormalized > 0.5f)
            {
                barColor = new Color(0.18f, 0.86f, 1f, 1f);
            }
            else if (displayedHealthNormalized > 0.25f)
            {
                barColor = new Color(1f, 0.78f, 0.22f, 1f);
            }
            else
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 14f);
                barColor = new Color(1f, 0.28f * pulse, 0.32f * pulse, 1f);
            }

            healthFillImage.color = barColor;
        }

        private void EnsureSongSelectPanel()
        {
            if (songSelectPanel != null)
            {
                return;
            }

            Transform canvasTransform = ResolveCanvasTransform();
            if (canvasTransform == null)
            {
                return;
            }

            songSelectPanel = new GameObject("SongSelectPanel", typeof(RectTransform), typeof(Image));
            songSelectPanel.transform.SetParent(canvasTransform, false);

            RectTransform panelRect = songSelectPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.38f, 0.06f);
            panelRect.anchorMax = new Vector2(0.97f, 0.94f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image bg = songSelectPanel.GetComponent<Image>();
            bg.color = new Color(0.04f, 0.09f, 0.18f, 0.95f);

            // Top Banner (skin songselect-top)
            GameObject headerBar = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
            headerBar.transform.SetParent(songSelectPanel.transform, false);
            RectTransform headerBarRect = headerBar.GetComponent<RectTransform>();
            headerBarRect.anchorMin = new Vector2(0f, 0.855f);
            headerBarRect.anchorMax = Vector2.one;
            headerBarRect.offsetMin = Vector2.zero;
            headerBarRect.offsetMax = Vector2.zero;

            Image headerImg = headerBar.GetComponent<Image>();
            if (songSelectTopSprite != null)
            {
                headerImg.sprite = songSelectTopSprite;
                headerImg.color = new Color(0.86f, 0.93f, 1f, 0.96f);
            }
            else
            {
                headerImg.color = new Color(0.08f, 0.17f, 0.34f, 0.98f);
            }
            headerImg.raycastTarget = false;

            GameObject headerScrim = new GameObject("HeaderScrim", typeof(RectTransform), typeof(Image));
            headerScrim.transform.SetParent(headerBar.transform, false);
            RectTransform scrimRect = headerScrim.GetComponent<RectTransform>();
            scrimRect.anchorMin = Vector2.zero;
            scrimRect.anchorMax = Vector2.one;
            scrimRect.offsetMin = Vector2.zero;
            scrimRect.offsetMax = Vector2.zero;
            Image scrimImg = headerScrim.GetComponent<Image>();
            scrimImg.color = new Color(0.04f, 0.09f, 0.20f, 0.45f);
            scrimImg.raycastTarget = false;

            GameObject headerObj = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
            headerObj.transform.SetParent(headerBar.transform, false);
            RectTransform headerRect = headerObj.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.04f, 0.12f);
            headerRect.anchorMax = new Vector2(0.68f, 0.92f);
            headerRect.offsetMin = Vector2.zero;
            headerRect.offsetMax = Vector2.zero;

            TextMeshProUGUI headerTmp = headerObj.GetComponent<TextMeshProUGUI>();
            headerTmp.text = "SELECT SONG";
            headerTmp.fontSize = 32f;
            headerTmp.fontStyle = FontStyles.Bold;
            headerTmp.alignment = TextAlignmentOptions.MidlineLeft;
            headerTmp.color = Color.white;
            headerTmp.raycastTarget = false;

            Shadow headerShadow = headerObj.GetComponent<Shadow>();
            headerShadow.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.85f);
            headerShadow.effectDistance = new Vector2(2f, -2f);

            GameObject countObj = new GameObject("SongCountBadge", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
            countObj.transform.SetParent(headerBar.transform, false);
            RectTransform countRect = countObj.GetComponent<RectTransform>();
            countRect.anchorMin = new Vector2(0.66f, 0.12f);
            countRect.anchorMax = new Vector2(0.96f, 0.92f);
            countRect.offsetMin = Vector2.zero;
            countRect.offsetMax = Vector2.zero;

            TextMeshProUGUI countTmp = countObj.GetComponent<TextMeshProUGUI>();
            countTmp.fontSize = 18f;
            countTmp.fontStyle = FontStyles.Bold;
            countTmp.alignment = TextAlignmentOptions.MidlineRight;
            countTmp.color = new Color(0.75f, 0.94f, 1f, 1f);
            countTmp.raycastTarget = false;

            Shadow countShadow = countObj.GetComponent<Shadow>();
            countShadow.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.85f);
            countShadow.effectDistance = new Vector2(1.5f, -1.5f);

            // Scrollable Song List
            GameObject scrollObj = new GameObject("SongScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            scrollObj.transform.SetParent(songSelectPanel.transform, false);
            RectTransform scrollRectTransform = scrollObj.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0.025f, 0.145f);
            scrollRectTransform.anchorMax = new Vector2(0.975f, 0.84f);
            scrollRectTransform.offsetMin = Vector2.zero;
            scrollRectTransform.offsetMax = Vector2.zero;

            GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(scrollObj.transform, false);
            RectTransform contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = contentObj.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.padding = new RectOffset(6, 6, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scrollRect = scrollObj.GetComponent<ScrollRect>();
            scrollRect.viewport = scrollRectTransform;
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;

            int osuStandardCount = PopulateSongList(contentObj.transform);
            countTmp.text = $"{osuStandardCount} Beatmaps";

            // Bottom Footer Bar (skin songselect-bottom)
            GameObject footerBar = new GameObject("FooterBar", typeof(RectTransform), typeof(Image));
            footerBar.transform.SetParent(songSelectPanel.transform, false);
            RectTransform footerRect = footerBar.GetComponent<RectTransform>();
            footerRect.anchorMin = Vector2.zero;
            footerRect.anchorMax = new Vector2(1f, 0.135f);
            footerRect.offsetMin = Vector2.zero;
            footerRect.offsetMax = Vector2.zero;

            Image footerImg = footerBar.GetComponent<Image>();
            if (songSelectBottomSprite != null)
            {
                footerImg.sprite = songSelectBottomSprite;
                footerImg.color = new Color(0.82f, 0.90f, 1f, 0.95f);
            }
            else
            {
                footerImg.color = new Color(0.07f, 0.14f, 0.27f, 0.98f);
            }
            footerImg.raycastTarget = false;

            GameObject closeBtnObj = CreateStyledActionButton(
                "CloseSelectButton",
                footerBar.transform,
                "BACK",
                new Vector2(0.03f, 0.18f),
                new Vector2(0.28f, 0.84f),
                new Color(0.18f, 0.26f, 0.42f, 0.96f),
                () =>
                {
                    SetSongSelectVisible(false);
                });
            if (closeBtnObj != null && closeBtnObj.TryGetComponent(out ModernButtonHover closeHover) && AudioManager.Instance != null)
            {
                closeHover.ConfigureAudioOverrides(null, AudioManager.Instance.MenuBackClip);
            }

            GameObject playBtnObj = CreateStyledActionButton(
                "PlaySelectedButton",
                footerBar.transform,
                "PLAY SELECTED",
                new Vector2(0.60f, 0.18f),
                new Vector2(0.97f, 0.84f),
                new Color(0.11f, 0.60f, 0.92f, 0.98f),
                OnPlaySelectedSongClicked);

            if (playBtnObj != null && string.IsNullOrEmpty(selectedBeatmapPath))
            {
                TargetSpawner spawner = FindAnyObjectByType<TargetSpawner>();
                if (spawner != null)
                {
                    selectedBeatmapPath = spawner.BeatmapRelativePath;
                }
            }

            RefreshSongSelectHighlight();
        }

        private int PopulateSongList(Transform listParent)
        {
            songEntryUis.Clear();
            List<string> discovered = BeatmapParser.DiscoverBeatmapsInStreamingAssets("Songs");

            TargetSpawner spawner = FindAnyObjectByType<TargetSpawner>();
            if (string.IsNullOrEmpty(selectedBeatmapPath) && spawner != null)
            {
                selectedBeatmapPath = spawner.CurrentBeatmap != null
                    ? spawner.CurrentBeatmap.beatmapRelativePath
                    : spawner.BeatmapRelativePath;
            }

            AudioClip selectClip = AudioManager.Instance != null ? AudioManager.Instance.SelectDifficultyClip : null;
            int addedCount = 0;

            for (int i = 0; i < discovered.Count; i++)
            {
                string path = discovered[i];
                BeatmapData header = BeatmapParser.ParseBeatmapHeaderFromStreamingAssets(path);
                if (header.mode != 0)
                {
                    continue;
                }

                addedCount++;
                string title = string.IsNullOrWhiteSpace(header.title) ? path : header.title;
                string artist = string.IsNullOrWhiteSpace(header.artist) ? "Unknown Artist" : header.artist;
                string mapper = string.IsNullOrWhiteSpace(header.creator) ? string.Empty : $" // {header.creator}";
                string diff = string.IsNullOrWhiteSpace(header.version) ? "Normal" : header.version;

                GameObject itemObj = new GameObject($"Song_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                itemObj.transform.SetParent(listParent, false);

                RectTransform rect = itemObj.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(0f, 114f);

                Image cardImg = itemObj.GetComponent<Image>();
                if (songCardBgSprite != null)
                {
                    cardImg.sprite = songCardBgSprite;
                    cardImg.color = new Color(0.32f, 0.46f, 0.68f, 0.94f);
                    cardImg.preserveAspect = false;
                }
                else
                {
                    cardImg.color = new Color(0.10f, 0.19f, 0.34f, 0.94f);
                }

                GameObject textObj = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
                textObj.transform.SetParent(itemObj.transform, false);
                RectTransform textRect = textObj.GetComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0.035f, 0.08f);
                textRect.anchorMax = new Vector2(0.70f, 0.92f);
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                TextMeshProUGUI infoTmp = textObj.GetComponent<TextMeshProUGUI>();
                infoTmp.text = $"<b>{title}</b>\n<size=18><color=#E3F4FF>{artist}{mapper}  •  [{diff}]</color></size>";
                infoTmp.fontSize = 25f;
                infoTmp.alignment = TextAlignmentOptions.MidlineLeft;
                infoTmp.color = Color.white;
                infoTmp.raycastTarget = false;

                Shadow infoShadow = textObj.GetComponent<Shadow>();
                infoShadow.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.85f);
                infoShadow.effectDistance = new Vector2(1.5f, -1.5f);

                GameObject metaObj = new GameObject("Stats", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
                metaObj.transform.SetParent(itemObj.transform, false);
                RectTransform metaRect = metaObj.GetComponent<RectTransform>();
                metaRect.anchorMin = new Vector2(0.68f, 0.50f);
                metaRect.anchorMax = new Vector2(0.875f, 0.90f);
                metaRect.offsetMin = Vector2.zero;
                metaRect.offsetMax = Vector2.zero;

                TextMeshProUGUI metaTmp = metaObj.GetComponent<TextMeshProUGUI>();
                metaTmp.text = $"HP {header.hpDrainRate:0.0}  OD {header.overallDifficulty:0.0}";
                metaTmp.fontSize = 15f;
                metaTmp.fontStyle = FontStyles.Bold;
                metaTmp.alignment = TextAlignmentOptions.BottomRight;
                metaTmp.color = new Color(0.88f, 0.96f, 1f, 0.95f);
                metaTmp.raycastTarget = false;

                Shadow metaShadow = metaObj.GetComponent<Shadow>();
                metaShadow.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.85f);
                metaShadow.effectDistance = new Vector2(1f, -1f);

                GameObject statusObj = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
                statusObj.transform.SetParent(itemObj.transform, false);
                RectTransform statusRect = statusObj.GetComponent<RectTransform>();
                statusRect.anchorMin = new Vector2(0.68f, 0.12f);
                statusRect.anchorMax = new Vector2(0.875f, 0.50f);
                statusRect.offsetMin = Vector2.zero;
                statusRect.offsetMax = Vector2.zero;

                TextMeshProUGUI statusTmp = statusObj.GetComponent<TextMeshProUGUI>();
                statusTmp.text = string.Empty;
                statusTmp.fontSize = 16f;
                statusTmp.fontStyle = FontStyles.Bold;
                statusTmp.alignment = TextAlignmentOptions.TopRight;
                statusTmp.color = new Color(0.32f, 0.96f, 1f, 1f);
                statusTmp.raycastTarget = false;

                Shadow statusShadow = statusObj.GetComponent<Shadow>();
                statusShadow.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.9f);
                statusShadow.effectDistance = new Vector2(1f, -1f);

                string capturedPath = path;
                Button btn = itemObj.GetComponent<Button>();
                btn.targetGraphic = cardImg;
                btn.onClick.AddListener(() => OnSongSelected(capturedPath));

                ModernButtonHover hover = itemObj.AddComponent<ModernButtonHover>();
                hover.ConfigureHoverAnimation(1.02f, 0.985f, 8f);
                hover.ConfigureAudioOverrides(null, selectClip);

                songEntryUis.Add(new SongEntryUi
                {
                    beatmapRelativePath = capturedPath,
                    cardImage = btn.targetGraphic as Image ?? cardImg,
                    statusText = statusTmp
                });
            }

            return addedCount;
        }

        private void OnSongSelected(string beatmapPath)
        {
            selectedBeatmapPath = beatmapPath;
            RefreshSongSelectHighlight();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SelectBeatmap(beatmapPath);
            }
        }

        private void OnPlaySelectedSongClicked()
        {
            SetSongSelectVisible(false);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGame(selectedBeatmapPath);
            }
        }

        private void RefreshSongSelectHighlight()
        {
            bool hasCardSprite = songCardBgSprite != null;
            for (int i = 0; i < songEntryUis.Count; i++)
            {
                SongEntryUi entry = songEntryUis[i];
                bool isSelected = string.Equals(entry.beatmapRelativePath, selectedBeatmapPath, System.StringComparison.OrdinalIgnoreCase);
                if (entry.cardImage != null)
                {
                    if (hasCardSprite)
                    {
                        entry.cardImage.color = isSelected
                            ? new Color(0.62f, 0.86f, 1.00f, 1f)
                            : new Color(0.30f, 0.44f, 0.64f, 0.92f);
                    }
                    else
                    {
                        entry.cardImage.color = isSelected
                            ? new Color(0.16f, 0.36f, 0.62f, 0.98f)
                            : new Color(0.10f, 0.17f, 0.31f, 0.92f);
                    }
                }

                if (entry.statusText != null)
                {
                    entry.statusText.text = isSelected ? "SELECTED" : string.Empty;
                }
            }
        }

        private GameObject CreateStyledActionButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = btnObj.GetComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(btnObj.transform, false);
            RectTransform lblRect = lblObj.GetComponent<RectTransform>();
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = Vector2.zero;
            lblRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = lblObj.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 23f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            ModernButtonHover hover = btnObj.AddComponent<ModernButtonHover>();
            hover.ConfigureHoverAnimation(1.03f, 0.97f, 0f);

            return btnObj;
        }

        private Sprite GetGradeSprite(string normalizedGrade)
        {
            switch (normalizedGrade)
            {
                case "SS":
                case "X":
                    return gradeXSprite;
                case "S":
                    return gradeSSprite;
                case "A":
                    return gradeASprite;
                case "B":
                    return gradeBSprite;
                case "C":
                    return gradeCSprite;
                default:
                    return gradeDSprite;
            }
        }

        private void EnhanceResultPanelVisuals()
        {
            if (resultVisualsEnhanced || resultPanel == null)
            {
                return;
            }

            resultVisualsEnhanced = true;

            if (resultPanel.TryGetComponent(out Image panelBackdrop))
            {
                panelBackdrop.color = rankingPanelSprite != null
                    ? new Color(0.92f, 0.96f, 1f, 0.98f)
                    : new Color(0.04f, 0.05f, 0.09f, 0.88f);
            }

            if (rankingPanelSprite != null)
            {
                GameObject overlayObj = new GameObject("RankingSkinOverlay", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                overlayObj.transform.SetParent(resultPanel.transform, false);
                overlayObj.transform.SetAsFirstSibling();

                RectTransform overlayRect = overlayObj.GetComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;

                Image overlayImage = overlayObj.GetComponent<Image>();
                overlayImage.sprite = rankingPanelSprite;
                overlayImage.color = Color.white;
                overlayImage.preserveAspect = false;
                overlayImage.raycastTarget = false;

                AspectRatioFitter fitter = overlayObj.GetComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 2732f / 1332f;
            }

            Transform cardTransform = resultPanel.transform.Find("ResultCard");
            if (cardTransform != null)
            {
                if (rankingPanelSprite != null && cardTransform is RectTransform cardRect)
                {
                    cardRect.anchorMin = new Vector2(0.04f, 0.12f);
                    cardRect.anchorMax = new Vector2(0.46f, 0.86f);
                    cardRect.offsetMin = Vector2.zero;
                    cardRect.offsetMax = Vector2.zero;
                    cardRect.pivot = new Vector2(0.5f, 0.5f);

                    if (cardTransform.TryGetComponent(out Image cardImage))
                    {
                        cardImage.color = new Color(0.07f, 0.13f, 0.24f, 0.88f);
                    }

                    CenterStatText(resultScoreText);
                    CenterStatText(resultMaxComboText);
                    CenterStatText(resultAccuracyText);
                }

                Transform retryTransform = cardTransform.Find("RetryButton");
                if (retryTransform != null && rankingRetrySprite != null)
                {
                    if (retryTransform.TryGetComponent(out Image retryImage))
                    {
                        retryImage.sprite = rankingRetrySprite;
                        retryImage.color = Color.white;
                        retryImage.preserveAspect = true;
                    }

                    if (retryTransform is RectTransform retryRect)
                    {
                        retryRect.sizeDelta = new Vector2(280f, 68f);
                    }

                    Transform labelTransform = retryTransform.Find("Label");
                    if (labelTransform != null)
                    {
                        labelTransform.gameObject.SetActive(false);
                    }
                }

                Transform menuTransform = cardTransform.Find("MenuButton");
                if (menuTransform != null && menuTransform.TryGetComponent(out Image menuImage))
                {
                    menuImage.color = new Color(0.11f, 0.24f, 0.42f, 0.96f);
                }
            }

            GameObject gradeObj = new GameObject("ResultGradeBadge", typeof(RectTransform), typeof(Image));
            gradeObj.transform.SetParent(resultPanel.transform, false);
            resultGradeBadgeRect = gradeObj.GetComponent<RectTransform>();
            resultGradeBadgeRect.anchorMin = new Vector2(0.67f, 0.45f);
            resultGradeBadgeRect.anchorMax = new Vector2(0.95f, 0.83f);
            resultGradeBadgeRect.offsetMin = Vector2.zero;
            resultGradeBadgeRect.offsetMax = Vector2.zero;

            resultGradeBadgeImage = gradeObj.GetComponent<Image>();
            resultGradeBadgeImage.preserveAspect = true;
            resultGradeBadgeImage.raycastTarget = false;
            gradeObj.SetActive(false);

            GameObject perfectObj = new GameObject("ResultPerfectBadge", typeof(RectTransform), typeof(Image));
            perfectObj.transform.SetParent(resultPanel.transform, false);
            RectTransform perfectRect = perfectObj.GetComponent<RectTransform>();
            perfectRect.anchorMin = new Vector2(0.70f, 0.34f);
            perfectRect.anchorMax = new Vector2(0.92f, 0.44f);
            perfectRect.offsetMin = Vector2.zero;
            perfectRect.offsetMax = Vector2.zero;

            resultPerfectBadgeImage = perfectObj.GetComponent<Image>();
            resultPerfectBadgeImage.sprite = rankingPerfectSprite;
            resultPerfectBadgeImage.preserveAspect = true;
            resultPerfectBadgeImage.raycastTarget = false;
            perfectObj.SetActive(false);
        }

        private void EnsurePausePanel()
        {
            if (pausePanel != null)
            {
                return;
            }

            pausePanel = BuildOverlayScreenPanel("PausePanel", "PauseOverlayArt", pauseOverlaySprite, out Transform artParent);
            if (pausePanel == null)
            {
                return;
            }

            bool hasArt = pauseOverlaySprite != null;
            CreateOverlayHotspotButton(
                "ContinueButton",
                artParent,
                new Vector2(0.790f, 0.608f),
                new Vector2(0.962f, 0.674f),
                hasArt,
                "Continue",
                pauseContinueClickSound,
                OnPauseContinueClicked);

            CreateOverlayHotspotButton(
                "RetryButton",
                artParent,
                new Vector2(0.790f, 0.445f),
                new Vector2(0.962f, 0.511f),
                hasArt,
                "Retry",
                pauseRetryClickSound,
                OnPauseRetryClicked);

            CreateOverlayHotspotButton(
                "BackButton",
                artParent,
                new Vector2(0.790f, 0.283f),
                new Vector2(0.962f, 0.349f),
                hasArt,
                "Back to Menu",
                pauseBackClickSound,
                OnPauseBackClicked);

            pausePanel.SetActive(false);
        }

        private void EnsureFailPanel()
        {
            if (failPanel != null)
            {
                return;
            }

            failPanel = BuildOverlayScreenPanel("FailPanel", "FailOverlayArt", failBackgroundSprite, out Transform artParent);
            if (failPanel == null)
            {
                return;
            }

            bool hasArt = failBackgroundSprite != null;
            CreateOverlayHotspotButton(
                "FailRetryButton",
                artParent,
                new Vector2(0.790f, 0.445f),
                new Vector2(0.962f, 0.511f),
                hasArt,
                "Retry",
                pauseRetryClickSound,
                OnPauseRetryClicked);

            CreateOverlayHotspotButton(
                "FailBackButton",
                artParent,
                new Vector2(0.790f, 0.283f),
                new Vector2(0.962f, 0.349f),
                hasArt,
                "Back to Menu",
                pauseBackClickSound,
                OnPauseBackClicked);

            failPanel.SetActive(false);
        }

        private GameObject BuildOverlayScreenPanel(string panelName, string artName, Sprite overlaySprite, out Transform artTransform)
        {
            artTransform = null;
            Transform canvasTransform = ResolveCanvasTransform();
            if (canvasTransform == null)
            {
                return null;
            }

            GameObject panelObj = new GameObject(panelName, typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(canvasTransform, false);
            if (resultPanel != null)
            {
                panelObj.transform.SetSiblingIndex(resultPanel.transform.GetSiblingIndex());
            }

            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image backdrop = panelObj.GetComponent<Image>();
            backdrop.color = new Color(0.06f, 0.13f, 0.24f, 0.92f);
            backdrop.raycastTarget = true;

            GameObject artObj = new GameObject(artName, typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            artObj.transform.SetParent(panelObj.transform, false);

            RectTransform artRect = artObj.GetComponent<RectTransform>();
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;

            Image artImage = artObj.GetComponent<Image>();
            artImage.sprite = overlaySprite;
            artImage.color = Color.white;
            artImage.raycastTarget = false;
            artImage.enabled = overlaySprite != null;

            AspectRatioFitter fitter = artObj.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 2732f / 1536f;

            artTransform = artObj.transform;
            return panelObj;
        }

        private void CreateOverlayHotspotButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool hasOverlayArt,
            string fallbackLabel,
            AudioClip clickClip,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = btnObj.GetComponent<Image>();
            image.color = hasOverlayArt ? Color.white : new Color(0.14f, 0.32f, 0.58f, 0.92f);
            image.raycastTarget = true;

            Button button = btnObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = hasOverlayArt ? new Color(1f, 1f, 1f, 0f) : Color.white,
                highlightedColor = hasOverlayArt ? new Color(1f, 1f, 1f, 0.22f) : new Color(0.85f, 0.95f, 1f, 1f),
                pressedColor = hasOverlayArt ? new Color(0.75f, 0.92f, 1f, 0.34f) : new Color(0.65f, 0.85f, 1f, 1f),
                selectedColor = hasOverlayArt ? new Color(1f, 1f, 1f, 0f) : new Color(0.85f, 0.95f, 1f, 1f),
                disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
            button.onClick.AddListener(onClick);

            if (!hasOverlayArt)
            {
                GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObj.transform.SetParent(btnObj.transform, false);
                RectTransform labelRect = labelObj.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;

                TextMeshProUGUI tmp = labelObj.GetComponent<TextMeshProUGUI>();
                tmp.text = fallbackLabel;
                tmp.fontSize = 30f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
            }

            ModernButtonHover hover = btnObj.AddComponent<ModernButtonHover>();
            hover.ConfigureHoverAnimation(1.03f, 0.98f, 0f);
            hover.ConfigureAudioOverrides(pauseHoverSound, clickClip);

            button.enabled = false;
            button.enabled = true;
        }

        private void OnPauseContinueClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeGame();
            }
        }

        private void OnPauseRetryClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGame(selectedBeatmapPath);
            }
        }

        private void OnPauseBackClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMenu();
            }
        }

        private void EnsureCountdownOverlay()
        {
            if (countdownImage != null || hudPanel == null)
            {
                return;
            }

            GameObject countdownObj = new GameObject("CountdownImage", typeof(RectTransform), typeof(Image));
            countdownObj.transform.SetParent(hudPanel.transform, false);

            countdownRect = countdownObj.GetComponent<RectTransform>();
            countdownRect.anchorMin = new Vector2(0.5f, 0.5f);
            countdownRect.anchorMax = new Vector2(0.5f, 0.5f);
            countdownRect.pivot = new Vector2(0.5f, 0.5f);
            countdownRect.anchoredPosition = Vector2.zero;
            countdownRect.sizeDelta = new Vector2(480f, 432f);

            countdownImage = countdownObj.GetComponent<Image>();
            countdownImage.preserveAspect = true;
            countdownImage.raycastTarget = false;
            countdownObj.SetActive(false);
        }

        private void SetCountdownVisible(bool visible)
        {
            if (countdownImage != null)
            {
                countdownImage.gameObject.SetActive(visible);
            }
        }

        private void UpdateResultBadgeAnimation()
        {
            if (!isAnimatingResultBadge || resultGradeBadgeImage == null || resultPanel == null || !resultPanel.activeSelf)
            {
                return;
            }

            resultAnimElapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(resultAnimElapsed / 0.25f);
            float scale = Mathf.Lerp(1.35f, 1f, 1f - Mathf.Pow(1f - progress, 3f));

            if (resultGradeBadgeRect != null)
            {
                resultGradeBadgeRect.localScale = Vector3.one * scale;
            }

            Color c = resultGradeBadgeImage.color;
            c.a = progress;
            resultGradeBadgeImage.color = c;

            if (progress >= 1f)
            {
                isAnimatingResultBadge = false;
            }
        }

        private void UpdateCountdown()
        {
            if (!countdownActive || hudPanel == null || !hudPanel.activeSelf)
            {
                return;
            }

            GameManager gm = GameManager.Instance;
            AudioManager am = AudioManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || am == null || !am.IsSongRunning)
            {
                return;
            }

            EnsureCountdownOverlay();
            if (countdownImage == null)
            {
                return;
            }

            float relMs = am.BgmTimeMs - countdownGoTimeMs;
            if (relMs >= 450f)
            {
                countdownActive = false;
                SetCountdownVisible(false);
                return;
            }

            int targetStage = -1;
            float stageStart = 0f;
            float stageEnd = 0f;
            Sprite stageSprite = null;
            AudioClip stageClip = null;

            if (relMs >= 0f)
            {
                targetStage = 3;
                stageStart = 0f;
                stageEnd = 450f;
                stageSprite = goSprite;
                stageClip = goSound;
            }
            else if (relMs >= -600f)
            {
                targetStage = 2;
                stageStart = -600f;
                stageEnd = 0f;
                stageSprite = count1Sprite;
                stageClip = count1Sound;
            }
            else if (relMs >= -1200f)
            {
                targetStage = 1;
                stageStart = -1200f;
                stageEnd = -600f;
                stageSprite = count2Sprite;
                stageClip = count2Sound;
            }
            else if (relMs >= -1800f)
            {
                targetStage = 0;
                stageStart = -1800f;
                stageEnd = -1200f;
                stageSprite = count3Sprite;
                stageClip = count3Sound;
            }
            else
            {
                SetCountdownVisible(false);
                return;
            }

            if (targetStage > countdownStage)
            {
                countdownStage = targetStage;
                if (stageSprite != null)
                {
                    countdownImage.sprite = stageSprite;
                    SetCountdownVisible(true);
                }
                else
                {
                    SetCountdownVisible(false);
                }

                if (stageClip != null)
                {
                    am.PlayHitSound(stageClip, 0.85f);
                }
            }
            else if (stageSprite != null && !countdownImage.gameObject.activeSelf)
            {
                countdownImage.sprite = stageSprite;
                SetCountdownVisible(true);
            }

            if (countdownImage.gameObject.activeSelf && countdownRect != null)
            {
                float p = Mathf.Clamp01((relMs - stageStart) / Mathf.Max(1f, stageEnd - stageStart));
                float scale = Mathf.Lerp(1.3f, 1f, Mathf.Clamp01(p / 0.25f));
                float alpha = p >= 0.7f ? 1f - Mathf.Clamp01((p - 0.7f) / 0.3f) : 1f;
                countdownRect.localScale = Vector3.one * scale;
                countdownImage.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        private static void CenterStatText(TMP_Text statText)
        {
            if (statText == null)
            {
                return;
            }

            statText.alignment = TextAlignmentOptions.Center;
            if (statText.rectTransform != null)
            {
                Vector2 pos = statText.rectTransform.anchoredPosition;
                Vector2 size = statText.rectTransform.sizeDelta;
                statText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                statText.rectTransform.anchoredPosition = new Vector2(0f, pos.y);
                statText.rectTransform.sizeDelta = new Vector2(640f, size.y);
            }
        }

#if UNITY_EDITOR
        private void ResolveMissingSkinAssetsInEditor()
        {
            if (rankingPanelSprite == null) rankingPanelSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-panel.png");
            if (gradeXSprite == null) gradeXSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-X.png");
            if (gradeSSprite == null) gradeSSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-S.png");
            if (gradeASprite == null) gradeASprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-A.png");
            if (gradeBSprite == null) gradeBSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-B.png");
            if (gradeCSprite == null) gradeCSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-C.png");
            if (gradeDSprite == null) gradeDSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-D.png");
            if (rankingPerfectSprite == null) rankingPerfectSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-perfect.png");
            if (rankingRetrySprite == null) rankingRetrySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/ranking-retry.png");
            if (applauseSound == null) applauseSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/applause.wav");

            if (pauseOverlaySprite == null) pauseOverlaySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/pause-overlay.png");
            if (failBackgroundSprite == null) failBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/fail-background.png");
            if (pauseHoverSound == null) pauseHoverSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/pause-hover.mp3");
            if (pauseContinueClickSound == null) pauseContinueClickSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/pause-continue-click.wav");
            if (pauseRetryClickSound == null) pauseRetryClickSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/pause-retry-click.wav");
            if (pauseBackClickSound == null) pauseBackClickSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/pause-back-click.wav");

            if (menuSnowSprite == null) menuSnowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/menu-snow.png");
            if (count3Sprite == null) count3Sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/count3.png");
            if (count2Sprite == null) count2Sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/count2.png");
            if (count1Sprite == null) count1Sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/count1.png");
            if (goSprite == null) goSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/go.png");
            if (count3Sound == null) count3Sound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/count3s.wav");
            if (count2Sound == null) count2Sound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/count2s.wav");
            if (count1Sound == null) count1Sound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/count1s.wav");
            if (goSound == null) goSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Skin/gos.wav");

            if (songSelectTopSprite == null) songSelectTopSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/songselect-top.png");
            if (songSelectBottomSprite == null) songSelectBottomSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/songselect-bottom.png");
            if (songCardBgSprite == null) songCardBgSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Skin/UI/menu-button-background.png");
            if (progressPieSprite == null) progressPieSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/CircleSprite.png");
        }
#endif

        private void EnsureKeyOverlay()
        {
            if (keyOverlayRoot != null || hudPanel == null)
            {
                return;
            }

            keyOverlayRoot = new GameObject("KeyOverlay", typeof(RectTransform), typeof(VerticalLayoutGroup));
            keyOverlayRoot.transform.SetParent(hudPanel.transform, false);

            RectTransform rootRect = keyOverlayRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(1f, 0.5f);
            rootRect.anchorMax = new Vector2(1f, 0.5f);
            rootRect.pivot = new Vector2(1f, 0.5f);
            rootRect.anchoredPosition = new Vector2(-24f, 0f);
            rootRect.sizeDelta = new Vector2(76f, 204f);

            VerticalLayoutGroup layout = keyOverlayRoot.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Color keyActive = new Color(0.18f, 0.85f, 1f, 0.94f);
            Color mouseActive = new Color(1f, 0.42f, 0.72f, 0.94f);
            k1Slot = CreateKeyOverlaySlot("K1", keyOverlayRoot.transform, keyActive);
            k2Slot = CreateKeyOverlaySlot("K2", keyOverlayRoot.transform, keyActive);
            m1Slot = CreateKeyOverlaySlot("M1", keyOverlayRoot.transform, mouseActive);
        }

        private static KeyOverlaySlot CreateKeyOverlaySlot(string keyName, Transform parent, Color activeColor)
        {
            GameObject slotObj = new GameObject($"Key_{keyName}", typeof(RectTransform), typeof(Image));
            slotObj.transform.SetParent(parent, false);

            RectTransform rect = slotObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(74f, 60f);

            Color idleColor = new Color(0.05f, 0.10f, 0.19f, 0.78f);
            Image bg = slotObj.GetComponent<Image>();
            bg.color = idleColor;
            bg.raycastTarget = false;

            GameObject titleObj = new GameObject("KeyLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(slotObj.transform, false);
            RectTransform titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.45f);
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = keyName;
            titleTmp.fontSize = 18f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            titleTmp.raycastTarget = false;

            GameObject countObj = new GameObject("KeyCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            countObj.transform.SetParent(slotObj.transform, false);
            RectTransform countRect = countObj.GetComponent<RectTransform>();
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = new Vector2(1f, 0.48f);
            countRect.offsetMin = Vector2.zero;
            countRect.offsetMax = Vector2.zero;

            TextMeshProUGUI countTmp = countObj.GetComponent<TextMeshProUGUI>();
            countTmp.text = "0";
            countTmp.fontSize = 15f;
            countTmp.fontStyle = FontStyles.Bold;
            countTmp.alignment = TextAlignmentOptions.Center;
            countTmp.color = new Color(0.76f, 0.90f, 1f, 0.95f);
            countTmp.raycastTarget = false;

            return new KeyOverlaySlot
            {
                rect = rect,
                bgImage = bg,
                countText = countTmp,
                count = 0,
                idleColor = idleColor,
                activeColor = activeColor
            };
        }

        private void UpdateKeyOverlay()
        {
            if (keyOverlayRoot == null || hudPanel == null || !hudPanel.activeSelf)
            {
                return;
            }

            bool isPlaying = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            if (isPlaying)
            {
                if (GameplayInput.IsPrimaryKeyPressedThisFrame())
                {
                    k1Slot.count++;
                    UpdateKeyOverlaySlotCountText(k1Slot);
                }

                if (GameplayInput.IsSecondaryKeyPressedThisFrame())
                {
                    k2Slot.count++;
                    UpdateKeyOverlaySlotCountText(k2Slot);
                }

                if (GameplayInput.IsMouseLeftPressedThisFrame())
                {
                    m1Slot.count++;
                    UpdateKeyOverlaySlotCountText(m1Slot);
                }
            }

            UpdateKeyOverlaySlotVisual(ref k1Slot, isPlaying && GameplayInput.IsPrimaryKeyHeld());
            UpdateKeyOverlaySlotVisual(ref k2Slot, isPlaying && GameplayInput.IsSecondaryKeyHeld());
            UpdateKeyOverlaySlotVisual(ref m1Slot, isPlaying && GameplayInput.IsMouseLeftHeld());
        }

        private static void UpdateKeyOverlaySlotVisual(ref KeyOverlaySlot slot, bool isHeld)
        {
            if (slot.bgImage != null)
            {
                Color targetColor = isHeld ? slot.activeColor : slot.idleColor;
                slot.bgImage.color = Color.Lerp(slot.bgImage.color, targetColor, 1f - Mathf.Exp(-24f * Time.unscaledDeltaTime));
            }

            if (slot.rect != null)
            {
                Vector3 targetScale = Vector3.one * (isHeld ? 1.09f : 1f);
                slot.rect.localScale = Vector3.Lerp(slot.rect.localScale, targetScale, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            }
        }

        private static void UpdateKeyOverlaySlotCountText(KeyOverlaySlot slot)
        {
            if (slot.countText != null)
            {
                slot.countText.text = slot.count.ToString();
            }
        }

        private void UpdateComboBounce()
        {
            if (comboText == null || comboText.rectTransform == null || hudPanel == null || !hudPanel.activeSelf)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            comboBounceScale = Mathf.Lerp(comboBounceScale, 1f, t);
            comboText.rectTransform.localScale = Vector3.one * comboBounceScale;
        }

        private void EnsureProgressPie()
        {
            if (progressPieRoot != null || hudPanel == null)
            {
                return;
            }

            progressPieRoot = new GameObject("SongProgressTimer", typeof(RectTransform));
            progressPieRoot.transform.SetParent(hudPanel.transform, false);

            RectTransform rootRect = progressPieRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(1f, 1f);
            rootRect.anchorMax = new Vector2(1f, 1f);
            rootRect.pivot = new Vector2(1f, 1f);
            rootRect.anchoredPosition = new Vector2(-60f, -166f);
            rootRect.sizeDelta = new Vector2(236f, 40f);

            GameObject timeObj = new GameObject("TimeText", typeof(RectTransform), typeof(TextMeshProUGUI));
            timeObj.transform.SetParent(progressPieRoot.transform, false);
            RectTransform timeRect = timeObj.GetComponent<RectTransform>();
            timeRect.anchorMin = new Vector2(0f, 0f);
            timeRect.anchorMax = new Vector2(1f, 1f);
            timeRect.offsetMin = Vector2.zero;
            timeRect.offsetMax = new Vector2(-46f, 0f);

            progressTimeText = timeObj.GetComponent<TextMeshProUGUI>();
            progressTimeText.text = "00:00 / 00:00";
            progressTimeText.fontSize = 18f;
            progressTimeText.fontStyle = FontStyles.Bold;
            progressTimeText.alignment = TextAlignmentOptions.MidlineRight;
            progressTimeText.color = new Color(0.85f, 0.94f, 1f, 0.95f);
            progressTimeText.raycastTarget = false;

            GameObject trackObj = new GameObject("PieTrack", typeof(RectTransform), typeof(Image));
            trackObj.transform.SetParent(progressPieRoot.transform, false);
            RectTransform trackRect = trackObj.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(1f, 0.5f);
            trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.pivot = new Vector2(1f, 0.5f);
            trackRect.anchoredPosition = Vector2.zero;
            trackRect.sizeDelta = new Vector2(36f, 36f);

            Image trackImg = trackObj.GetComponent<Image>();
            trackImg.sprite = progressPieSprite;
            trackImg.color = new Color(0.06f, 0.12f, 0.22f, 0.88f);
            trackImg.raycastTarget = false;

            GameObject fillObj = new GameObject("PieFill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(trackObj.transform, false);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(30f, 30f);

            progressPieFill = fillObj.GetComponent<Image>();
            progressPieFill.sprite = progressPieSprite;
            progressPieFill.color = new Color(0.24f, 0.88f, 1f, 0.96f);
            progressPieFill.raycastTarget = false;
            if (progressPieSprite != null)
            {
                progressPieFill.type = Image.Type.Filled;
                progressPieFill.fillMethod = Image.FillMethod.Radial360;
                progressPieFill.fillOrigin = (int)Image.Origin360.Top;
                progressPieFill.fillClockwise = true;
                progressPieFill.fillAmount = 0f;
            }
            else
            {
                progressPieFill.enabled = false;
            }
        }

        private void UpdateProgressPie()
        {
            if (progressPieRoot == null || hudPanel == null || !hudPanel.activeSelf || AudioManager.Instance == null)
            {
                return;
            }

            float progress = AudioManager.Instance.SongProgressNormalized;
            if (progressPieFill != null)
            {
                progressPieFill.fillAmount = progress;
            }

            if (progressTimeText != null)
            {
                float elapsed = AudioManager.Instance.SongElapsedSec;
                float total = AudioManager.Instance.SongLengthSec;
                progressTimeText.text = $"{FormatTime(elapsed)} / {FormatTime(total)}";
            }
        }

        private static string FormatTime(float seconds)
        {
            int totalSec = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            return $"{mins:00}:{secs:00}";
        }

        private void EnsureSettingsPanel()
        {
            if (settingsPanel != null)
            {
                return;
            }

            Transform canvasTransform = ResolveCanvasTransform();
            if (canvasTransform == null)
            {
                return;
            }

            settingsPanel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            settingsPanel.transform.SetParent(canvasTransform, false);

            RectTransform panelRect = settingsPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.40f, 0.10f);
            panelRect.anchorMax = new Vector2(0.96f, 0.90f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image bg = settingsPanel.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.10f, 0.20f, 0.96f);

            GameObject headerBar = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
            headerBar.transform.SetParent(settingsPanel.transform, false);
            RectTransform headerBarRect = headerBar.GetComponent<RectTransform>();
            headerBarRect.anchorMin = new Vector2(0f, 0.855f);
            headerBarRect.anchorMax = Vector2.one;
            headerBarRect.offsetMin = Vector2.zero;
            headerBarRect.offsetMax = Vector2.zero;
            Image headerBg = headerBar.GetComponent<Image>();
            headerBg.color = new Color(0.08f, 0.18f, 0.35f, 0.98f);
            headerBg.raycastTarget = false;

            GameObject headerObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerObj.transform.SetParent(headerBar.transform, false);
            RectTransform titleRect = headerObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.045f, 0.1f);
            titleRect.anchorMax = new Vector2(0.7f, 0.9f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            TextMeshProUGUI titleTmp = headerObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "SETTINGS";
            titleTmp.fontSize = 32f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = new Color(0.45f, 0.92f, 1f, 1f);
            titleTmp.raycastTarget = false;

            GameObject rowsObj = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup));
            rowsObj.transform.SetParent(settingsPanel.transform, false);
            RectTransform rowsRect = rowsObj.GetComponent<RectTransform>();
            rowsRect.anchorMin = new Vector2(0.045f, 0.16f);
            rowsRect.anchorMax = new Vector2(0.955f, 0.83f);
            rowsRect.offsetMin = Vector2.zero;
            rowsRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup rowsLayout = rowsObj.GetComponent<VerticalLayoutGroup>();
            rowsLayout.spacing = 12f;
            rowsLayout.childControlWidth = true;
            rowsLayout.childControlHeight = false;
            rowsLayout.childForceExpandWidth = true;
            rowsLayout.childForceExpandHeight = false;

            CreateSettingsSliderRow(rowsObj.transform, "BGM Volume", 0f, 1f, wholeNumbers: false, out bgmVolumeSlider, out bgmVolumeValueText, OnBgmVolumeChanged);
            CreateSettingsSliderRow(rowsObj.transform, "SFX / Hitsound", 0f, 1f, wholeNumbers: false, out sfxVolumeSlider, out sfxVolumeValueText, OnSfxVolumeChanged);
            CreateSettingsSliderRow(rowsObj.transform, "Background Dim", 0f, 0.95f, wholeNumbers: false, out bgDimSlider, out bgDimValueText, OnBgDimChanged);
            CreateSettingsSliderRow(rowsObj.transform, "Audio Offset", -150f, 150f, wholeNumbers: true, out audioOffsetSlider, out audioOffsetValueText, OnAudioOffsetChanged);
            CreateSettingsSliderRow(rowsObj.transform, "Cursor Size", 0.6f, 1.8f, wholeNumbers: false, out cursorScaleSlider, out cursorScaleValueText, OnCursorScaleChanged);
            CreateSettingsToggleRow(rowsObj.transform, "No-Fail Mode", OnNoFailToggleClicked);

            CreateStyledActionButton(
                "ResetSettingsButton",
                settingsPanel.transform,
                "RESET DEFAULT",
                new Vector2(0.045f, 0.04f),
                new Vector2(0.36f, 0.13f),
                new Color(0.24f, 0.28f, 0.40f, 0.98f),
                OnResetSettingsClicked);

            GameObject closeBtn = CreateStyledActionButton(
                "CloseSettingsButton",
                settingsPanel.transform,
                "CLOSE",
                new Vector2(0.64f, 0.04f),
                new Vector2(0.955f, 0.13f),
                new Color(0.11f, 0.60f, 0.92f, 0.98f),
                () =>
                {
                    PlayerPrefs.Save();
                    SetSettingsVisible(false);
                });
            if (closeBtn != null && closeBtn.TryGetComponent(out ModernButtonHover closeHover) && AudioManager.Instance != null)
            {
                closeHover.ConfigureAudioOverrides(null, AudioManager.Instance.MenuBackClip);
            }

            SyncSettingsControlsFromRuntime();
        }

        private static void CreateSettingsSliderRow(
            Transform parent,
            string label,
            float minVal,
            float maxVal,
            bool wholeNumbers,
            out Slider slider,
            out TextMeshProUGUI valueText,
            UnityEngine.Events.UnityAction<float> onValueChanged)
        {
            GameObject rowObj = new GameObject($"Row_{label}", typeof(RectTransform), typeof(Image));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(0f, 64f);
            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.color = new Color(0.09f, 0.16f, 0.30f, 0.85f);
            rowBg.raycastTarget = false;

            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(rowObj.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.03f, 0f);
            labelRect.anchorMax = new Vector2(0.35f, 1f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            TextMeshProUGUI labelTmp = labelObj.GetComponent<TextMeshProUGUI>();
            labelTmp.text = label;
            labelTmp.fontSize = 20f;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.color = Color.white;
            labelTmp.raycastTarget = false;

            GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderObj.transform.SetParent(rowObj.transform, false);
            RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.37f, 0.22f);
            sliderRect.anchorMax = new Vector2(0.79f, 0.78f);
            sliderRect.offsetMin = Vector2.zero;
            sliderRect.offsetMax = Vector2.zero;

            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.34f);
            bgRect.anchorMax = new Vector2(1f, 0.66f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bgObj.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.16f, 1f);

            GameObject fillAreaObj = new GameObject("FillArea", typeof(RectTransform));
            fillAreaObj.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRect = fillAreaObj.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.34f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.66f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillObj.GetComponent<Image>().color = new Color(0.18f, 0.85f, 1f, 1f);

            GameObject handleAreaObj = new GameObject("HandleSlideArea", typeof(RectTransform));
            handleAreaObj.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRect = handleAreaObj.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleObj.transform.SetParent(handleAreaObj.transform, false);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(20f, 26f);
            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.color = Color.white;

            slider = sliderObj.GetComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.wholeNumbers = wholeNumbers;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.onValueChanged.AddListener(onValueChanged);

            GameObject valueObj = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valueObj.transform.SetParent(rowObj.transform, false);
            RectTransform valueRect = valueObj.GetComponent<RectTransform>();
            valueRect.anchorMin = new Vector2(0.81f, 0f);
            valueRect.anchorMax = new Vector2(0.97f, 1f);
            valueRect.offsetMin = Vector2.zero;
            valueRect.offsetMax = Vector2.zero;
            valueText = valueObj.GetComponent<TextMeshProUGUI>();
            valueText.fontSize = 19f;
            valueText.fontStyle = FontStyles.Bold;
            valueText.alignment = TextAlignmentOptions.MidlineRight;
            valueText.color = new Color(0.75f, 0.94f, 1f, 1f);
            valueText.raycastTarget = false;
        }

        private void CreateSettingsToggleRow(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject rowObj = new GameObject($"Row_{label}", typeof(RectTransform), typeof(Image));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(0f, 64f);
            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.color = new Color(0.09f, 0.16f, 0.30f, 0.85f);
            rowBg.raycastTarget = false;

            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(rowObj.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.03f, 0f);
            labelRect.anchorMax = new Vector2(0.65f, 1f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            TextMeshProUGUI labelTmp = labelObj.GetComponent<TextMeshProUGUI>();
            labelTmp.text = $"{label} <size=15><color=#A9D8FF>(Main tanpa gagal jika HP habis)</color></size>";
            labelTmp.fontSize = 20f;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.color = Color.white;
            labelTmp.raycastTarget = false;

            GameObject toggleBtnObj = CreateStyledActionButton(
                "NoFailToggleButton",
                rowObj.transform,
                "OFF",
                new Vector2(0.74f, 0.16f),
                new Vector2(0.97f, 0.84f),
                new Color(0.24f, 0.30f, 0.42f, 1f),
                onClick);
            if (toggleBtnObj != null)
            {
                Button btn = toggleBtnObj.GetComponent<Button>();
                noFailToggleBg = btn != null ? btn.targetGraphic as Image : null;
                noFailToggleText = toggleBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        private void SyncSettingsControlsFromRuntime()
        {
            isSyncingSettingsUi = true;

            float bgmVol = AudioManager.Instance != null ? AudioManager.Instance.BgmVolume : PlayerPrefs.GetFloat(GameManager.PrefBgmVolume, 1f);
            float sfxVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : PlayerPrefs.GetFloat(GameManager.PrefSfxVolume, 1f);
            BackgroundController bgCtrl = FindAnyObjectByType<BackgroundController>();
            float bgDim = bgCtrl != null ? bgCtrl.GameplayDimAlpha : PlayerPrefs.GetFloat(GameManager.PrefBgDim, 0.72f);
            float audioOffset = AudioManager.Instance != null ? AudioManager.Instance.AudioOffsetMs : PlayerPrefs.GetFloat(GameManager.PrefAudioOffsetMs, 0f);
            CursorTrailController cursorCtrl = FindAnyObjectByType<CursorTrailController>();
            float cursorScale = cursorCtrl != null ? cursorCtrl.UserCursorScaleMultiplier : PlayerPrefs.GetFloat(GameManager.PrefCursorScale, 1f);
            bool noFail = GameManager.Instance != null ? !GameManager.Instance.EnableFail : PlayerPrefs.GetInt(GameManager.PrefNoFail, 0) != 0;

            if (bgmVolumeSlider != null) bgmVolumeSlider.SetValueWithoutNotify(bgmVol);
            if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(sfxVol);
            if (bgDimSlider != null) bgDimSlider.SetValueWithoutNotify(bgDim);
            if (audioOffsetSlider != null) audioOffsetSlider.SetValueWithoutNotify(audioOffset);
            if (cursorScaleSlider != null) cursorScaleSlider.SetValueWithoutNotify(cursorScale);

            UpdateSettingsValueLabels(bgmVol, sfxVol, bgDim, audioOffset, cursorScale, noFail);
            isSyncingSettingsUi = false;
        }

        private void UpdateSettingsValueLabels(float bgmVol, float sfxVol, float bgDim, float audioOffset, float cursorScale, bool noFail)
        {
            if (bgmVolumeValueText != null) bgmVolumeValueText.text = $"{Mathf.RoundToInt(bgmVol * 100f)}%";
            if (sfxVolumeValueText != null) sfxVolumeValueText.text = $"{Mathf.RoundToInt(sfxVol * 100f)}%";
            if (bgDimValueText != null) bgDimValueText.text = $"{Mathf.RoundToInt(bgDim * 100f)}%";
            if (audioOffsetValueText != null)
            {
                int ms = Mathf.RoundToInt(audioOffset);
                audioOffsetValueText.text = ms > 0 ? $"+{ms} ms" : $"{ms} ms";
            }

            if (cursorScaleValueText != null) cursorScaleValueText.text = $"{cursorScale:0.00}x";

            if (noFailToggleText != null)
            {
                noFailToggleText.text = noFail ? "ON" : "OFF";
            }

            if (noFailToggleBg != null)
            {
                noFailToggleBg.color = noFail
                    ? new Color(0.14f, 0.72f, 0.56f, 1f)
                    : new Color(0.24f, 0.30f, 0.42f, 1f);
            }
        }

        private void OnBgmVolumeChanged(float value)
        {
            if (isSyncingSettingsUi) return;
            PlayerPrefs.SetFloat(GameManager.PrefBgmVolume, value);
            if (AudioManager.Instance != null) AudioManager.Instance.SetBgmVolume(value);
            if (bgmVolumeValueText != null) bgmVolumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnSfxVolumeChanged(float value)
        {
            if (isSyncingSettingsUi) return;
            PlayerPrefs.SetFloat(GameManager.PrefSfxVolume, value);
            if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(value);
            if (sfxVolumeValueText != null) sfxVolumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnBgDimChanged(float value)
        {
            if (isSyncingSettingsUi) return;
            PlayerPrefs.SetFloat(GameManager.PrefBgDim, value);
            BackgroundController bgCtrl = FindAnyObjectByType<BackgroundController>();
            if (bgCtrl != null) bgCtrl.SetGameplayDim(value);
            if (bgDimValueText != null) bgDimValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OnAudioOffsetChanged(float value)
        {
            if (isSyncingSettingsUi) return;
            int ms = Mathf.RoundToInt(value);
            PlayerPrefs.SetFloat(GameManager.PrefAudioOffsetMs, ms);
            if (AudioManager.Instance != null) AudioManager.Instance.SetAudioOffsetMs(ms);
            if (audioOffsetValueText != null) audioOffsetValueText.text = ms > 0 ? $"+{ms} ms" : $"{ms} ms";
        }

        private void OnCursorScaleChanged(float value)
        {
            if (isSyncingSettingsUi) return;
            PlayerPrefs.SetFloat(GameManager.PrefCursorScale, value);
            CursorTrailController cursorCtrl = FindAnyObjectByType<CursorTrailController>();
            if (cursorCtrl != null) cursorCtrl.SetCursorScaleMultiplier(value);
            if (cursorScaleValueText != null) cursorScaleValueText.text = $"{value:0.00}x";
        }

        private void OnNoFailToggleClicked()
        {
            bool currentNoFail = GameManager.Instance != null
                ? !GameManager.Instance.EnableFail
                : PlayerPrefs.GetInt(GameManager.PrefNoFail, 0) != 0;
            bool nextNoFail = !currentNoFail;
            PlayerPrefs.SetInt(GameManager.PrefNoFail, nextNoFail ? 1 : 0);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetEnableFail(!nextNoFail);
            }

            if (noFailToggleText != null) noFailToggleText.text = nextNoFail ? "ON" : "OFF";
            if (noFailToggleBg != null)
            {
                noFailToggleBg.color = nextNoFail
                    ? new Color(0.14f, 0.72f, 0.56f, 1f)
                    : new Color(0.24f, 0.30f, 0.42f, 1f);
            }
        }

        private void OnResetSettingsClicked()
        {
            PlayerPrefs.SetFloat(GameManager.PrefBgmVolume, 1f);
            PlayerPrefs.SetFloat(GameManager.PrefSfxVolume, 1f);
            PlayerPrefs.SetFloat(GameManager.PrefBgDim, 0.72f);
            PlayerPrefs.SetFloat(GameManager.PrefAudioOffsetMs, 0f);
            PlayerPrefs.SetFloat(GameManager.PrefCursorScale, 1f);
            PlayerPrefs.SetInt(GameManager.PrefNoFail, 0);
            PlayerPrefs.Save();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ApplySavedSettings();
            }

            SyncSettingsControlsFromRuntime();
        }
    }
}
