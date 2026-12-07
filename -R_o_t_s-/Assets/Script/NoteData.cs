[System.Serializable]
public class NoteData
{
    public float hitTime;       // Время, когда нота прилетает к мишени
    public int lane;            // Дорожка (0-4)
    public bool isHold;         // Это холд-нота? (протяжная)
    public float holdDuration;  // Сколько секунд её нужно держать
}