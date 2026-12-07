using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;

public class GameplayManager : MonoBehaviour
{
    [Header("Ссылки на объекты")]
    public GameObject notePrefab;
    public RectTransform[] laneContainers;
    public HitZone[] hitZones;
    public AudioSource musicSource;
    public ScoreManager scoreManager;

    [Header("Настройки детектора вокала")]
    public float minTimeBetweenNotes = 0.2f; // Спавним чаще (на каждое слово)
    public float sensitivity = 1.2f;         // Чувствительность (меньше = больше нот)
    public int freqStart = 5;                // Захватываем голос и бит
    public int freqEnd = 60;                 // Частоты человеческого голоса

    private float lastNoteTime = 0f;
    private Key[] laneKeys = new Key[5];
    private bool wasPlaying = false;
    private float[] spectrumData = new float[512];
    private List<float> energyHistory = new List<float>();

    void Start()
    {
        for (int i = 0; i < 5; i++)
        {
            string savedKey = PlayerPrefs.GetString($"LaneKey_{i}", GetDefaultKey(i));
            System.Enum.TryParse<Key>(savedKey, true, out laneKeys[i]);
        }
    }

    void Update()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            wasPlaying = true;
            DetectBeats();
        }
        else if (wasPlaying && musicSource != null && !musicSource.isPlaying && musicSource.time >= musicSource.clip.length - 0.1f)
        {
            wasPlaying = false;
            EndGame();
        }

        if (Keyboard.current != null)
        {
            for (int i = 0; i < 5; i++)
            {
                if (Keyboard.current[laneKeys[i]].wasPressedThisFrame)
                {
                    CheckHit(i);
                }
            }
        }
    }

    void DetectBeats()
    {
        musicSource.GetSpectrumData(spectrumData, 0, FFTWindow.BlackmanHarris);

        float currentEnergy = 0f;
        for (int i = freqStart; i < freqEnd; i++)
        {
            currentEnergy += spectrumData[i];
        }

        energyHistory.Add(currentEnergy);
        if (energyHistory.Count > 43) energyHistory.RemoveAt(0);

        float averageEnergy = energyHistory.Average();

        // Если слышим резкий звук (слово или удар)
        if (currentEnergy > averageEnergy * sensitivity && Time.time - lastNoteTime > minTimeBetweenNotes)
        {
            SpawnNote(Random.Range(0, 5));
            lastNoteTime = Time.time;
        }
    }

    void EndGame()
    {
        MainMenu menu = FindAnyObjectByType<MainMenu>();
        if (menu != null) menu.ShowEndScreen();
    }

    void CheckHit(int laneIndex)
    {
        NoteMover[] activeNotes = FindObjectsByType<NoteMover>(FindObjectsInactive.Exclude);
        foreach (NoteMover note in activeNotes)
        {
            if (note.laneIndex == laneIndex && hitZones[laneIndex].CheckHit(note))
            {
                if (scoreManager != null) scoreManager.AddHit();
                Destroy(note.gameObject);
                break;
            }
        }
    }

    void SpawnNote(int laneIndex)
    {
        GameObject newNote = Instantiate(notePrefab, laneContainers[laneIndex]);
        RectTransform noteRect = newNote.GetComponent<RectTransform>();
        NoteMover mover = newNote.GetComponent<NoteMover>();

        mover.laneIndex = laneIndex;

        noteRect.anchorMin = new Vector2(0.5f, 1f);
        noteRect.anchorMax = new Vector2(0.5f, 1f);
        noteRect.pivot = new Vector2(0.5f, 0.5f);
        noteRect.anchoredPosition = new Vector2(0, 0f);
    }

    private string GetDefaultKey(int index)
    {
        string[] keys = { "d", "f", "j", "k", "l" };
        return keys[index];
    }
}