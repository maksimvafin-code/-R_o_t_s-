using UnityEngine;

public class HitZone : MonoBehaviour
{
    public int laneIndex;
    public float hitWindow = 150f;
    private RectTransform myRect;

    void Start()
    {
        myRect = GetComponent<RectTransform>();
    }

    public bool CheckHit(NoteMover note)
    {
        // Проверяем расстояние по вертикали между нотой и мишенью
        float distance = Mathf.Abs(note.rectTransform.anchoredPosition.y - myRect.anchoredPosition.y);

        if (distance <= hitWindow)
        {
            return true;
        }
        return false;
    }
}