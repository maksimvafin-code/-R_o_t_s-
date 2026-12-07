using UnityEngine;

public class NoteMover : MonoBehaviour
{
    public float speed = 800f;
    public int laneIndex;
    public RectTransform rectTransform;

    private ScoreManager scoreManager;
    private float hitZoneY = -450f; // По умолчанию

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        scoreManager = FindAnyObjectByType<ScoreManager>();

        // Находим позицию мишени для нашей дорожки, чтобы знать, куда лететь
        GameplayManager gm = FindAnyObjectByType<GameplayManager>();
        if (gm != null && gm.hitZones != null && gm.hitZones.Length > laneIndex)
        {
            hitZoneY = gm.hitZones[laneIndex].GetComponent<RectTransform>().anchoredPosition.y;
        }
    }

    void Update()
    {
        // Двигаем ноту вниз
        rectTransform.anchoredPosition += Vector2.down * speed * Time.deltaTime;

        // Если нота улетела на 300 пикселей НИЖЕ мишени — это промах
        if (rectTransform.anchoredPosition.y < hitZoneY - 300f)
        {
            if (scoreManager != null)
                scoreManager.MissNote();

            Destroy(gameObject);
        }
    }
}