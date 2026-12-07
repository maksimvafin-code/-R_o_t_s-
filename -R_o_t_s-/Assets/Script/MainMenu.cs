using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.IO;
using System.Collections;
using SFB;
using TMPro;
using UnityEngine.InputSystem;

public class MainMenu : MonoBehaviour
{
    [Header("Панели меню")]
    public GameObject mainMenuPanel;
    public GameObject trackSelectionPanel;
    public GameObject confirmationPanel;
    public GameObject settingsPanel;
    public GameObject loadingPanel;
    public GameObject pausePanel;
    public GameObject endPanel;

    [Header("Экран окончания")]
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI finalComboText;

    [Header("Камеры")]
    public GameObject menuCamera;
    public GameObject gameCamera;

    [Header("Музыка")]
    public AudioSource menuMusicSource;
    public AudioSource audioSource;
    public AudioClip[] menuMusicClips;

    [Header("Элементы интерфейса")]
    public GameObject gameTitle;
    public GameObject trackListPanel;
    public Image menuBackground;
    public GameObject lanesContainer;
    public GameObject gameUI;

    [Header("Элементы настроек")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;
    public GameObject saveSettingsButton;

    [Header("Меню выбора трека")]
    public Transform contentParent;
    public GameObject trackButtonPrefab;
    public ScoreManager scoreManager;

    private string tracksFolderPath;
    private string currentTrackPath;
    private bool isPaused = false;

    void Start()
    {
        tracksFolderPath = Path.Combine(Application.persistentDataPath, "CustomTracks");
        if (!Directory.Exists(tracksFolderPath)) Directory.CreateDirectory(tracksFolderPath);

        if (trackListPanel != null) trackListPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (lanesContainer != null) lanesContainer.SetActive(false);
        if (gameUI != null) gameUI.SetActive(false);

        LoadSettings();
        RefreshTrackList();
        PlayRandomMenuMusic();
    }

    public void PlayRandomMenuMusic()
    {
        if (menuMusicClips != null && menuMusicClips.Length > 0)
        {
            int randomIndex = Random.Range(0, menuMusicClips.Length);
            menuMusicSource.clip = menuMusicClips[randomIndex];
            menuMusicSource.Play();
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (gameCamera.activeSelf && !endPanel.activeSelf)
            {
                if (settingsPanel.activeSelf) OnSettingsBackButtonClicked();
                else if (isPaused) ResumeGame();
                else PauseGame();
            }
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && gameCamera.activeSelf && !isPaused && !endPanel.activeSelf)
        {
            PauseGame();
        }
    }

    public void OnPlayButtonClicked()
    {
        mainMenuPanel.SetActive(false);
        trackSelectionPanel.SetActive(true);
        if (trackListPanel != null) trackListPanel.SetActive(true);
        gameTitle.SetActive(false);
        RefreshTrackList();
    }

    public void PlayTrack(string path)
    {
        currentTrackPath = path;
        StartCoroutine(LoadAndPlayTrack(path));
    }

    IEnumerator LoadAndPlayTrack(string path)
    {
        loadingPanel.SetActive(true);
        if (menuMusicSource != null) menuMusicSource.Stop();

        yield return new WaitForEndOfFrame();

        trackSelectionPanel.SetActive(false);
        trackListPanel.SetActive(false);
        menuCamera.SetActive(false);
        gameCamera.SetActive(true);

        if (menuBackground != null) menuBackground.enabled = false;
        if (scoreManager != null) scoreManager.ResetScore();

        string uri = "file://" + path;
        AudioClip originalClip = null;

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.ConnectionError || www.result == UnityWebRequest.Result.ProtocolError)
                Debug.LogError($"Ошибка загрузки аудио: {www.error}");
            else
                originalClip = DownloadHandlerAudioClip.GetContent(www);
        }

        if (originalClip == null) yield break;

        // Ищем файл вокала
        AudioClip beatmapClip = originalClip;
        string vocalsPath = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_vocals.mp3");

        if (File.Exists(vocalsPath))
        {
            Debug.Log("Найден отдельный файл с вокалом! Анализируем его.");
            string vocalUri = "file://" + vocalsPath;

            using (UnityWebRequest wwwVocal = UnityWebRequestMultimedia.GetAudioClip(vocalUri, AudioType.MPEG))
            {
                yield return wwwVocal.SendWebRequest();
                if (wwwVocal.result == UnityWebRequest.Result.Success)
                {
                    beatmapClip = DownloadHandlerAudioClip.GetContent(wwwVocal);
                }
            }
        }
        else
        {
            Debug.LogWarning("Файл вокала не найден. Анализируем полный трек.");
        }

        yield return new WaitForSeconds(1f);
        loadingPanel.SetActive(false);

        if (lanesContainer != null) lanesContainer.SetActive(true);
        if (gameUI != null) gameUI.SetActive(true);

        GameplayManager gm = FindAnyObjectByType<GameplayManager>();
        if (gm != null) gm.StartGame(beatmapClip);

        yield return new WaitForSeconds(2f);

        audioSource.clip = originalClip;
        audioSource.Play();
    }

    public void ShowEndScreen()
    {
        if (lanesContainer != null) lanesContainer.SetActive(false);
        if (gameUI != null) gameUI.SetActive(false);
        endPanel.SetActive(true);

        if (scoreManager != null)
        {
            finalScoreText.text = $"СЧЕТ: {scoreManager.currentScore}";
            finalComboText.text = $"МАКС. КОМБО: {scoreManager.maxCombo}";
        }
    }

    public void OnEndReturnButtonClicked()
    {
        endPanel.SetActive(false);
        ExitToMenuFromPause();
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        audioSource.Pause();
        pausePanel.SetActive(true);
        if (lanesContainer != null) lanesContainer.SetActive(false);
        if (gameUI != null) gameUI.SetActive(false);
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        audioSource.UnPause();
        pausePanel.SetActive(false);
        if (lanesContainer != null) lanesContainer.SetActive(true);
        if (gameUI != null) gameUI.SetActive(true);
    }

    public void RestartTrack()
    {
        if (string.IsNullOrEmpty(currentTrackPath)) return;
        isPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        audioSource.Stop();
        StartCoroutine(LoadAndPlayTrack(currentTrackPath));
    }

    public void ExitToMenuFromPause()
    {
        isPaused = false;
        Time.timeScale = 1f;
        audioSource.Stop();
        currentTrackPath = "";

        pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);

        gameCamera.SetActive(false);
        menuCamera.SetActive(true);

        if (menuBackground != null) menuBackground.enabled = true;
        if (lanesContainer != null) lanesContainer.SetActive(false);
        if (gameUI != null) gameUI.SetActive(false);

        mainMenuPanel.SetActive(true);
        gameTitle.SetActive(true);
        trackSelectionPanel.SetActive(false);
        trackListPanel.SetActive(false);

        PlayRandomMenuMusic();
    }

    public void OnSettingsButtonClicked()
    {
        if (gameCamera.activeSelf) pausePanel.SetActive(false);
        else mainMenuPanel.SetActive(false);

        settingsPanel.SetActive(true);
        gameTitle.SetActive(false);
        saveSettingsButton.SetActive(false);
    }

    public void OnSettingsBackButtonClicked()
    {
        LoadSettings();
        settingsPanel.SetActive(false);

        if (gameCamera.activeSelf) pausePanel.SetActive(true);
        else
        {
            mainMenuPanel.SetActive(true);
            gameTitle.SetActive(true);
        }
    }

    public void OnVolumeChanged(float value) { AudioListener.volume = value; saveSettingsButton.SetActive(true); }
    public void OnFullscreenToggled(bool isFullscreen) { Screen.fullScreenMode = isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; saveSettingsButton.SetActive(true); }
    public void OnSaveSettingsClicked() { PlayerPrefs.SetFloat("GameVolume", volumeSlider.value); PlayerPrefs.SetInt("IsFullscreen", fullscreenToggle.isOn ? 1 : 0); PlayerPrefs.Save(); saveSettingsButton.SetActive(false); }

    public void RefreshTrackList()
    {
        foreach (Transform child in contentParent) Destroy(child.gameObject);
        string[] trackFiles = Directory.GetFiles(tracksFolderPath, "*.mp3");
        foreach (string filePath in trackFiles)
        {
            if (filePath.Contains("_vocals")) continue; // Скрываем вокал

            GameObject btnObj = Instantiate(trackButtonPrefab, contentParent);
            TrackItemUI item = btnObj.GetComponent<TrackItemUI>();
            if (item != null) item.Setup(filePath, this);
        }
    }

    public void OnAddTrackButtonClicked()
    {
        var extensions = new[] { new ExtensionFilter("MP3 Files", "mp3") };

        // ЧЕТКИЙ ЗАГОЛОВОК ОКНА №1
        string[] musicPaths = StandaloneFileBrowser.OpenFilePanel(
            "ШАГ 1: ВЫБЕРИТЕ САМУ ПЕСНЮ (С МУЗЫКОЙ)",
            "",
            extensions,
            false);

        if (musicPaths.Length > 0 && !string.IsNullOrEmpty(musicPaths[0]))
        {
            string musicSourcePath = musicPaths[0];
            string fileName = Path.GetFileName(musicSourcePath);
            string musicDestPath = Path.Combine(tracksFolderPath, fileName);

            File.Copy(musicSourcePath, musicDestPath, true);

            // ЧЕТКИЙ ЗАГОЛОВОК ОКНА №2
            string[] vocalPaths = StandaloneFileBrowser.OpenFilePanel(
                "ШАГ 2: ВЫБЕРИТЕ ГОЛОС (ВОКАЛ) ДЛЯ ЭТОЙ ПЕСНИ",
                "",
                extensions,
                false);

            if (vocalPaths.Length > 0 && !string.IsNullOrEmpty(vocalPaths[0]))
            {
                string baseName = Path.GetFileNameWithoutExtension(fileName);
                string vocalDestPath = Path.Combine(tracksFolderPath, baseName + "_vocals.mp3");

                File.Copy(vocalPaths[0], vocalDestPath, true);
                Debug.Log("Трек и вокал успешно добавлены!");
            }
            else
            {
                Debug.Log("Вокал не выбран. Игра будет анализировать полный трек.");
            }

            RefreshTrackList();
        }
    }

    public void OnBackButtonClicked()
    {
        trackSelectionPanel.SetActive(false);
        if (trackListPanel != null) trackListPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
        gameTitle.SetActive(true);
        audioSource.Stop();
    }

    public void OnExitButtonClicked() { confirmationPanel.SetActive(true); }

    public void OnConfirmExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnCancelExitClicked() { confirmationPanel.SetActive(false); }

    private void LoadSettings()
    {
        float v = PlayerPrefs.GetFloat("GameVolume", 1f);
        volumeSlider.SetValueWithoutNotify(v);
        AudioListener.volume = v;
        int f = PlayerPrefs.GetInt("IsFullscreen", 0);
        Screen.fullScreenMode = (f == 1) ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        fullscreenToggle.SetIsOnWithoutNotify(f == 1);
    }
}