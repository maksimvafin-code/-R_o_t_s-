using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;

    public int currentScore { get; private set; } = 0;
    public int maxCombo { get; private set; } = 0;
    private int currentCombo = 0;

    public void AddHit()
    {
        currentCombo++;
        if (currentCombo > maxCombo) maxCombo = currentCombo; // Запоминаем рекорд

        currentScore += 100 + (currentCombo * 10);
        UpdateUI();
    }

    public void MissNote()
    {
        currentCombo = 0;
        UpdateUI();
    }

    public void ResetScore()
    {
        currentScore = 0;
        currentCombo = 0;
        maxCombo = 0;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (scoreText != null) scoreText.text = $"Score: {currentScore}";
        if (comboText != null)
            comboText.text = currentCombo > 1 ? $"Combo: {currentCombo}" : "";
    }
}