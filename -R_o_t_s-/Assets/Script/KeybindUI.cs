using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class KeybindUI : MonoBehaviour
{
    public int laneIndex;
    public TextMeshProUGUI keyText;
    private bool isWaitingForInput = false;

    void Start()
    {
        string defaultKey = GetDefaultKey(laneIndex);
        string savedKey = PlayerPrefs.GetString($"LaneKey_{laneIndex}", defaultKey);
        keyText.text = savedKey;
    }

    public void OnRebindButtonClicked()
    {
        if (isWaitingForInput) return;
        isWaitingForInput = true;
        keyText.text = "...";
    }

    void Update()
    {
        if (isWaitingForInput && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            foreach (KeyControl key in Keyboard.current.allKeys)
            {
                if (key.wasPressedThisFrame)
                {
                    // Игнорируем модификаторы (Shift, Ctrl, Alt, CapsLock и т.д.)
                    if (key.keyCode == Key.LeftShift || key.keyCode == Key.RightShift ||
                        key.keyCode == Key.LeftCtrl || key.keyCode == Key.RightCtrl ||
                        key.keyCode == Key.LeftAlt || key.keyCode == Key.RightAlt ||
                        key.keyCode == Key.CapsLock)
                    {
                        continue; // Пропускаем эту клавишу и ждем следующую
                    }

                    // Сохраняем физическое имя клавиши (не зависит от языка)
                    PlayerPrefs.SetString($"LaneKey_{laneIndex}", key.name);
                    PlayerPrefs.Save();
                    keyText.text = key.name; // Показываем игроку (например, "D" или "Space")
                    isWaitingForInput = false;
                    break;
                }
            }
        }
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