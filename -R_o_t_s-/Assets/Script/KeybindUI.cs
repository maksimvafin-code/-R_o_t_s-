using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class KeybindUI : MonoBehaviour
{
    public int laneIndex; // Номер дорожки (0, 1, 2, 3, 4)
    public TextMeshProUGUI keyText; // Текст на кнопке (например, "D")

    private bool isWaitingForInput = false;

    void Start()
    {
        // Загружаем сохраненную клавишу (по умолчанию D, F, J, K, L)
        string defaultKey = GetDefaultKey(laneIndex);
        string savedKey = PlayerPrefs.GetString($"LaneKey_{laneIndex}", defaultKey);
        keyText.text = savedKey;
    }

    public void OnRebindButtonClicked()
    {
        if (isWaitingForInput) return;
        isWaitingForInput = true;
        keyText.text = "press the key";
    }

    void Update()
    {
        if (isWaitingForInput)
        {
            // Используем новую систему ввода Unity для проверки любой нажатой клавиши
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                foreach (KeyControl key in Keyboard.current.allKeys)
                {
                    if (key.wasPressedThisFrame)
                    {
                        // Сохраняем клавишу
                        PlayerPrefs.SetString($"LaneKey_{laneIndex}", key.displayName);
                        PlayerPrefs.Save();

                        keyText.text = key.displayName;
                        isWaitingForInput = false;
                        break;
                    }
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
            default: return "?";
        }
    }
}