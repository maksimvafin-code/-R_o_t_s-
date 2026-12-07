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
        keyText.text = savedKey.ToUpper(); // Показываем красиво (большими буквами)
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
                    // Игнорируем модификаторы
                    if (key.keyCode == Key.LeftShift || key.keyCode == Key.RightShift ||
                        key.keyCode == Key.LeftCtrl || key.keyCode == Key.RightCtrl ||
                        key.keyCode == Key.LeftAlt || key.keyCode == Key.RightAlt ||
                        key.keyCode == Key.CapsLock)
                    {
                        continue;
                    }

                    // Сохраняем в нижнем регистре (например, "space" или "comma")
                    string keyName = key.name.ToLower();
                    PlayerPrefs.SetString($"LaneKey_{laneIndex}", keyName);
                    PlayerPrefs.Save();

                    keyText.text = keyName.ToUpper(); // Отображаем на экране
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
            case 0: return "d";
            case 1: return "f";
            case 2: return "j";
            case 3: return "k";
            case 4: return "l";
            default: return "d";
        }
    }
}