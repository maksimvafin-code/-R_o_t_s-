using UnityEngine;

public class NoteMover : MonoBehaviour
{
    public float speed = 500f;
    public int laneIndex; // Номер дорожки, к которой принадлежит нота
    public RectTransform rectTransform;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    void Update()
    {
        rectTransform.anchoredPosition += Vector2.down * speed * Time.deltaTime;

        // Если нота улетела ниже -1200 пикселей, удаляем её
        if (rectTransform.anchoredPosition.y < -1200f)
        {
            Destroy(gameObject);
        }
    }
}