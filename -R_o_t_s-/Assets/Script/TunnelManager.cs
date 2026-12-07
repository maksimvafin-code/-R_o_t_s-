using UnityEngine;

public class TunnelManager : MonoBehaviour
{
    [Header("Настройки генерации")]
    public GameObject tilePrefab;
    public int rings = 30;            // Сколько колец в длину
    public int tilesPerRing = 16;     // Сколько плит в одном кольце
    public float tunnelRadius = 10f;  // Радиус трубы
    public float ringSpacing = 5f;    // Расстояние между кольцами

    [Header("Закручивание (Спираль)")]
    public float twistSpeed = 1f;     // Скорость вращения трубы
    public float twistPerRing = 0.1f; // Сдвиг колец (создает эффект спирали)

    [Header("Реакция на музыку")]
    public AudioSource audioSource;
    public float bassMultiplier = 5f; // Насколько сильно бас расширяет трубу
    public float bounceAmount = 1f;   // Насколько плиты подпрыгивают
    public float bounceSpeed = 5f;    // Скорость волны

    private Transform[,] tiles;
    private float[] spectrumData = new float[512];

    void Start()
    {
        tiles = new Transform[rings, tilesPerRing];

        for (int r = 0; r < rings; r++)
        {
            for (int t = 0; t < tilesPerRing; t++)
            {
                float angle = (t / (float)tilesPerRing) * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * tunnelRadius;
                float y = Mathf.Sin(angle) * tunnelRadius;
                float z = r * ringSpacing;

                GameObject tile = Instantiate(tilePrefab, transform);
                tile.transform.localPosition = new Vector3(x, y, z);

                // Поворачиваем плиту лицом к центру трубы
                tile.transform.LookAt(transform.position + new Vector3(0, 0, z));

                tiles[r, t] = tile.transform;
            }
        }
    }

    void Update()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.GetSpectrumData(spectrumData, 0, FFTWindow.BlackmanHarris);
        }

        // Получаем силу басов
        float bass = (spectrumData[1] + spectrumData[2] + spectrumData[3]) / 3f;

        for (int r = 0; r < rings; r++)
        {
            // Закручивание колец
            float ringTwist = Time.time * twistSpeed + (r * twistPerRing);

            for (int t = 0; t < tilesPerRing; t++)
            {
                float baseAngle = (t / (float)tilesPerRing) * Mathf.PI * 2f;
                float finalAngle = baseAngle + ringTwist;

                // Волна для подпрыгивания
                float wave = Mathf.Sin(Time.time * bounceSpeed + r * 0.5f) * bounceAmount;

                // Радиус меняется от басов и волны
                float currentRadius = tunnelRadius + (bass * bassMultiplier) + wave;

                float x = Mathf.Cos(finalAngle) * currentRadius;
                float y = Mathf.Sin(finalAngle) * currentRadius;
                float z = r * ringSpacing; // Плиты никуда не летят по Z

                tiles[r, t].localPosition = new Vector3(x, y, z);
                tiles[r, t].LookAt(transform.position + new Vector3(0, 0, z));
            }
        }
    }
}