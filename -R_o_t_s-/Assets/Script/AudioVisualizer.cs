using UnityEngine;

public class AudioVisualizer : MonoBehaviour
{
    [Header("Настройки визуализации")]
    public AudioSource audioSource;      // Источник музыки (Canvas с AudioSource)
    public Transform[] tiles;            // Массив всех плит на сцене
    public float maxScale = 3f;          // Максимальный размер плиты при басе
    public float minScale = 1f;          // Минимальный размер (в покое)
    public float sensitivity = 10f;      // Чувствительность к музыке

    [Header("Частотные диапазоны")]
    public int bassBins = 64;            // Количество частот для "баса"

    private float[] spectrumData = new float[512];

    void Update()
    {
        if (audioSource == null || !audioSource.isPlaying || tiles.Length == 0)
            return;

        // 1. Получаем данные о спектре текущего аудио
        audioSource.GetSpectrumData(spectrumData, 0, FFTWindow.BlackmanHarris);

        // 2. Проходим по всем плитам и меняем их размер
        for (int i = 0; i < tiles.Length; i++)
        {
            // Каждой плите достается своя часть спектра
            float spectrumValue = spectrumData[i % bassBins];

            // Усиливаем сигнал, чтобы плиты реагировали заметнее
            float scale = minScale + (spectrumValue * sensitivity);

            // Ограничиваем максимальный размер
            scale = Mathf.Clamp(scale, minScale, maxScale);

            // Применяем размер к плите (можно менять только Y, чтобы они "росли" вверх)
            tiles[i].localScale = new Vector3(1f, scale, 1f);
        }
    }
}