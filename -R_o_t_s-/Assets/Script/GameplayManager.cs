using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class GameplayManager : MonoBehaviour
{
    [Header("Ссылки")]
    public GameObject notePrefab;
    public RectTransform[] laneContainers;
    public HitZone[] hitZones;
    public AudioSource musicSource;
    public ScoreManager scoreManager;

    [Header("Настройки Beat Saber")]
    public float travelTime = 1.5f;
    public float sensitivity = 1.15f;

    private List<NoteData> beatmap;
    private int nextNoteIndex = 0;
    private Key[] laneKeys = new Key[5];
    private bool isGameStarted = false;

    // Для отслеживания зажатых клавиш
    private bool[] isHolding = new bool[5];
    private NoteMover[] heldNotes = new NoteMover[5];

    void Start()
    {
        for (int i = 0; i < 5; i++)
        {
            string savedKey = PlayerPrefs.GetString($"LaneKey_{i}", GetDefaultKey(i));
            System.Enum.TryParse<Key>(savedKey, true, out laneKeys[i]);
        }
    }

    public void StartGame(AudioClip clip)
    {
        beatmap = AutoBeatmapGenerator.GenerateBeatmap(clip, sensitivity);
        nextNoteIndex = 0;
        isGameStarted = true;
    }

    void Update()
    {
        if (!isGameStarted || musicSource == null || !musicSource.isPlaying) return;

        float currentTime = musicSource.time;

        // Спавн нот
        while (nextNoteIndex < beatmap.Count && currentTime >= (beatmap[nextNoteIndex].hitTime - travelTime))
        {
            SpawnNote(beatmap[nextNoteIndex]);
            nextNoteIndex++;
        }

        // Проверка удержания
        if (Keyboard.current != null)
        {
            for (int i = 0; i < 5; i++)
            {
                bool isPressed = Keyboard.current[laneKeys[i]].isPressed;
                bool wasPressedThisFrame = Keyboard.current[laneKeys[i]].wasPressedThisFrame;

                if (wasPressedThisFrame)
                {
                    TrySlice(i);
                }

                // Если мы держим холд-ноту, но отпустили клавишу
                if (isHolding[i] && !isPressed)
                {
                    isHolding[i] = false;
                    if (heldNotes[i] != null)
                    {
                        // Отпустили раньше времени - ломаем комбо
                        scoreManager.MissNote();
                        Destroy(heldNotes[i].gameObject);
                        heldNotes[i] = null;
                    }
                }
                // Если держим, даем очки
                else if (isHolding[i] && isPressed)
                {
                    scoreManager.AddHit(); // Можно давать очки за каждый тик удержания
                }
            }
        }
    }

    void TrySlice(int laneIndex)
    {
        NoteMover[] activeNotes = FindObjectsByType<NoteMover>(FindObjectsInactive.Exclude);
        NoteMover closestNote = null;
        float closestDistance = 9999f;

        foreach (NoteMover note in activeNotes)
        {
            if (note.laneIndex == laneIndex)
            {
                float dist = Mathf.Abs(note.rectTransform.anchoredPosition.y - hitZones[laneIndex].GetComponent<RectTransform>().anchoredPosition.y);
                if (dist < closestDistance) { closestDistance = dist; closestNote = note; }
            }
        }

        if (closestNote != null && hitZones[laneIndex].CheckSlice(closestNote))
        {
            if (closestNote.isHold)
            {
                // Начали удержание
                isHolding[laneIndex] = true;
                heldNotes[laneIndex] = closestNote;
                scoreManager.AddHit();
            }
            else
            {
                scoreManager.AddHit();
                closestNote.Slice();
            }
        }
    }

    void SpawnNote(NoteData noteData)
    {
        GameObject newNote = Instantiate(notePrefab, laneContainers[noteData.lane]);
        RectTransform noteRect = newNote.GetComponent<RectTransform>();
        NoteMover mover = newNote.GetComponent<NoteMover>();

        mover.laneIndex = noteData.lane;
        mover.isHold = noteData.isHold;
        mover.holdDuration = noteData.holdDuration;

        noteRect.anchorMin = new Vector2(0.5f, 1f);
        noteRect.anchorMax = new Vector2(0.5f, 1f);

        // Если это холд, позиционируем иначе из-за pivot
        if (!noteData.isHold) noteRect.pivot = new Vector2(0.5f, 0.5f);

        noteRect.anchoredPosition = new Vector2(0, 0f);
    }

    private string GetDefaultKey(int index)
    {
        string[] keys = { "d", "f", "j", "k", "l" };
        return keys[index];
    }
}