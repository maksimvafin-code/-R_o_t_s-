
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;

public class TrackItemUI : MonoBehaviour
{
    [Header("Кнопки")]
    public Button selectButton;
    public Button playButton;
    public HoldToDelete deleteButton;

    [Header("Название трека")]
    public TextMeshProUGUI trackNameText;

    [Header("Цвета")]
    public Color normalColor = new Color(0.1f, 0.1f, 0.1f, 0.8f);
    public Color selectedColor = new Color(0.2f, 0.4f, 0.8f, 1f);

    [Header("Фон")]
    public Image backgroundImage;

    private string filePath;
    private MainMenu mainMenu;

    // Настройка элемента списка треков
    public void Setup(string path, MainMenu menu)
    {
        filePath = path;
        mainMenu = menu;

        // Отображаем название песни
        if (trackNameText != null)
        {
            trackNameText.text = Path.GetFileNameWithoutExtension(path);
        }

        // Устанавливаем обычный цвет
        if (backgroundImage != null)
        {
            backgroundImage.color = normalColor;
        }

        // Кнопка выбора трека
        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(SelectTrack);
            selectButton.onClick.AddListener(SelectTrack);
        }

        // Кнопка воспроизведения
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(PlayTrack);
            playButton.onClick.AddListener(PlayTrack);
        }
    }

    // Выбор трека
    public void SelectTrack()
    {
        if (backgroundImage != null)
        {
            backgroundImage.color = selectedColor;
        }
    }

    // Воспроизведение трека
    public void PlayTrack()
    {
        if (mainMenu == null || string.IsNullOrEmpty(filePath))
        {
            Debug.LogError("Не удалось запустить трек!");
            return;
        }

        mainMenu.PlayTrack(filePath);
    }

    // Удаление трека
    public void DeleteTrack()
    {
        if (string.IsNullOrEmpty(filePath))
            return;

        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                Debug.Log("Трек удалён: " + filePath);

                if (mainMenu != null)
                {
                    mainMenu.RefreshTrackList();
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Ошибка удаления трека: " + e.Message);
        }
    }
}
