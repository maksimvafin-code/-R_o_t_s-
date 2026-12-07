using UnityEngine;

public class HitZone : MonoBehaviour
{
    public int laneIndex;
    private RectTransform myRect;

    [Header("Зона попадания (пиксели)")]
    public float hitWindow = 80f; // 80 пикселей - комфортная зона

    void Start() { myRect = GetComponent<RectTransform>(); }

    public bool CheckSlice(NoteMover note)
    {
        float distance = Mathf.Abs(note.rectTransform.anchoredPosition.y - myRect.anchoredPosition.y);
        return distance <= hitWindow;
    }
}