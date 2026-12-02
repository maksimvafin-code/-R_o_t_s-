using UnityEngine;

public class HitZone : MonoBehaviour
{
    public int laneIndex;
    public float hitWindow = 200f; // Размер зоны попадания (в пикселях)
    private RectTransform myRect;

    void Start()
    {
        myRect = GetComponent<RectTransform>();
    }

    public bool CheckHit(NoteMover note)
    {
        // Считаем расстояние по вертикали между нотой и мишенью
        float distance = Mathf.Abs(note.rectTransform.anchoredPosition.y - myRect.anchoredPosition.y);

        // Если нота в пределах 200 пикселей от центра мишени
        if (distance <= hitWindow)
        {
            return true;
        }
        return false;
    }
}