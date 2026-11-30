using UnityEngine;
using UnityEngine.InputSystem;

public class GameplayManager : MonoBehaviour
{
    public GameObject notePrefab;
    public RectTransform[] laneContainers;
    public HitZone[] hitZones;
    public AudioSource musicSource;

    private float spawnTimer = 0f;
    private float timeBetweenNotes = 0.5f;
    private Key[] laneKeys = new Key[5];

    void Start()
    {
        for (int i = 0; i < 5; i++)
        {
            string defaultKey = GetDefaultKey(i);
            string savedKey = PlayerPrefs.GetString($"LaneKey_{i}", defaultKey);

            if (System.Enum.TryParse(savedKey, out Key parsedKey))
            {
                laneKeys[i] = parsedKey;
            }
            else
            {
                System.Enum.TryParse(defaultKey, out laneKeys[i]);
            }
        }
    }

    void Update()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= timeBetweenNotes)
            {
                SpawnNote(Random.Range(0, 5));
                spawnTimer = 0f;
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

    void CheckHit(int laneIndex)
    {
        // Современный метод вместо FindObjectsOfType
        NoteMover[] activeNotes = FindObjectsByType<NoteMover>(FindObjectsSortMode.None);

        foreach (NoteMover note in activeNotes)
        {
            if (note.laneIndex == laneIndex)
            {
                if (hitZones[laneIndex].CheckHit(note))
                {
                    Destroy(note.gameObject);
                    Debug.Log($"Попадание в дорожку {laneIndex}!");
                    break;
                }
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
        switch (index)
        {
            case 0: return "D";
            case 1: return "F";
            case 2: return "J";
            case 3: return "K";
            case 4: return "L";
            default: return "D";
        }
    }
}