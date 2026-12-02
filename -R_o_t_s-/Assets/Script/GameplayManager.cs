using UnityEngine;
using UnityEngine.InputSystem;

public class GameplayManager : MonoBehaviour
{
    public GameObject notePrefab;
    public RectTransform[] laneContainers;
    public HitZone[] hitZones;
    public AudioSource musicSource;
    public ScoreManager scoreManager;

    private float spawnTimer = 0f;
    private float timeBetweenNotes = 0.5f;
    private Key[] laneKeys = new Key[5];
    private bool wasPlaying = false;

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
        if (musicSource != null && musicSource.clip != null)
        {
            // Если музыка играет - спавним ноты
            if (musicSource.isPlaying)
            {
                wasPlaying = true;
                spawnTimer += Time.deltaTime;
                if (spawnTimer >= timeBetweenNotes)
                {
                    SpawnNote(Random.Range(0, 5));
                    spawnTimer = 0f;
                }
            }
            // Проверяем, что музыка реально ДОИГРАЛА до конца (а не просто свернули игру)
            else if (wasPlaying && musicSource.time >= musicSource.clip.length - 0.1f)
            {
                wasPlaying = false;
                EndGame();
            }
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