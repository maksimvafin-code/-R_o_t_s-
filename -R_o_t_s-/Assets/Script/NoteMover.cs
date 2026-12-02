using UnityEngine;

public class NoteMover : MonoBehaviour
{
    public float speed = 500f;
    public int laneIndex;
    public RectTransform rectTransform;

    private ScoreManager scoreManager;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        // Используем новый метод FindAnyObjectByType, чтобы не было предупреждений
        scoreManager = FindAnyObjectByType<ScoreManager>();
    }

    void Update()
    {
        rectTransform.anchoredPosition += Vector2.down * speed * Time.deltaTime;

        // Если нота улетела ниже -1200 пикселей (промах)
        if (rectTransform.anchoredPosition.y < -1200f)
        {
            if (scoreManager != null)
                scoreManager.MissNote(); // Сбрасываем комбо

            Destroy(gameObject);
        }
    }
}