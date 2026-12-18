using TMPro;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Mengelola visibilitas panel MainMenu, HUD, Result serta pembaruan teks statistik gameplay.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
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

        /// <summary>
        /// Menampilkan MainMenuPanel dan menyembunyikan panel lainnya.
        /// </summary>
        public void ShowMainMenu()
        {
            SetActivePanel(mainMenu: true, hud: false, result: false);
        }

        /// <summary>
        /// Menampilkan HUDPanel saat bermain dan menyembunyikan panel lainnya.
        /// </summary>
        public void ShowHUD()
        {
            SetActivePanel(mainMenu: false, hud: true, result: false);
        }

        /// <summary>
        /// Menampilkan ResultPanel beserta ringkasan skor, max combo, akurasi, grade, dan judgment.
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
            SetActivePanel(mainMenu: false, hud: false, result: true);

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

            if (resultJudgmentsText != null)
            {
                resultJudgmentsText.text =
                    $"Perfect: {perfectCount}  |  Great: {greatCount}  |  Good: {goodCount}  |  Miss: {missCount}";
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
        /// Memperbarui teks Combo pada HUD.
        /// </summary>
        public void UpdateCombo(int combo)
        {
            if (comboText != null)
            {
                comboText.text = $"{combo}x";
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
        /// Menampilkan teks Grade akhir (S, A, B, atau C) pada ResultPanel.
        /// </summary>
        public void UpdateResultGrade(string grade)
        {
            if (resultGradeText != null)
            {
                resultGradeText.text = string.IsNullOrEmpty(grade) ? "C" : grade;
            }
        }

        /// <summary>
        /// Mengatur status aktif/nonaktif untuk MainMenuPanel, HUDPanel, dan ResultPanel.
        /// </summary>
        private void SetActivePanel(bool mainMenu, bool hud, bool result)
        {
            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(mainMenu);
            }

            if (hudPanel != null)
            {
                hudPanel.SetActive(hud);
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(result);
            }
        }
    }
}
