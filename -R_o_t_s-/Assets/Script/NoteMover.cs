using UnityEngine;

public class NoteMover : MonoBehaviour
{
    public int laneIndex;
    public RectTransform rectTransform;
    public bool isHold; // Заполняется из GameplayManager
    public float holdDuration;

    private float speed;
    private float targetY;
    public bool isHeld = false; // Зажал ли игрок клавишу
    private bool isSliced = false;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        GameplayManager gm = FindAnyObjectByType<GameplayManager>();

        targetY = gm.hitZones[laneIndex].GetComponent<RectTransform>().anchoredPosition.y;
        float startY = rectTransform.anchoredPosition.y;
        speed = (startY - targetY) / gm.travelTime;

        // Если это протяжная нота - растягиваем её визуально
        if (isHold)
        {
            float extraHeight = holdDuration * speed;
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, rectTransform.sizeDelta.y + extraHeight);
            // Сдвигаем центр, чтобы голова ноты была на месте
            rectTransform.pivot = new Vector2(0.5f, 1f);
            rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, startY);
        }
    }

    void Update()
    {
        if (isSliced) return;

        rectTransform.anchoredPosition += Vector2.down * speed * Time.deltaTime;

        // Если нота (или её хвост) улетела ниже мишени
        float tailY = isHold ? rectTransform.anchoredPosition.y - rectTransform.sizeDelta.y : rectTransform.anchoredPosition.y;

        if (tailY < targetY - 100f)
        {
            ScoreManager sm = FindAnyObjectByType<ScoreManager>();
            if (sm != null && !isHold) sm.MissNote();
            Destroy(gameObject);
        }
    }

    public void Slice()
    {
        isSliced = true;
        if (!isHold) Destroy(gameObject);
    }
}