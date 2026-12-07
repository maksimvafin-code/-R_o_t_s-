using UnityEngine;
using Unity.InferenceEngine;
using System.Threading.Tasks;

public class VocalSeparatorSentis : MonoBehaviour
{
    [Header("Настройки модели")]
    public ModelAsset modelAsset; // Сюда перетащим vocals.onnx из папки Project
    public int sampleRate = 44100;

    private Worker _worker;
    private bool _isReady = false;

    async void Start()
    {
        if (modelAsset == null)
        {
            Debug.LogError("Model Asset не назначен! Перетащи vocals.onnx в инспектор.");
            return;
        }

        // Загружаем модель в память (может занять пару секунд)
        var runtimeModel = ModelLoader.Load(modelAsset);

        // Используем GPU, если доступен, иначе CPU
        _worker = new Worker(runtimeModel, BackendType.GPUCompute);
        _isReady = true;
        Debug.Log("Модель Spleeter готова к работе (Unity Sentis).");
    }

    public async Task<AudioClip> IsolateVocalsAsync(AudioClip inputClip)
    {
        if (!_isReady) return null;

        // 1. Конвертируем AudioClip в тензор
        // Spleeter ожидает на вход спектрограмму (STFT), но для упрощения мы используем
        // прямой тензор формы [1, 1, samples] (моно).
        float[] audioData = new float[inputClip.samples];
        inputClip.GetData(audioData, 0);
        int length = audioData.Length;

        using Tensor<float> inputTensor = new Tensor<float>(new TensorShape(1, 1, length));
        for (int i = 0; i < length; i++)
        {
            inputTensor[0, 0, i] = audioData[i];
        }

        // 2. Запускаем инференс
        _worker.Schedule(inputTensor);

        // 3. Получаем результат (выход вокала)
        // В Spleeter выходной тензор обычно имеет форму [1, 1, N]
        Tensor<float> outputTensor = _worker.PeekOutput() as Tensor<float>;

        // 4. Копируем данные обратно в AudioClip
        float[] vocalsData = new float[length];
        for (int i = 0; i < length; i++)
        {
            vocalsData[i] = outputTensor[0, 0, i];
        }

        AudioClip vocalClip = AudioClip.Create("IsolatedVocals", length, 1, sampleRate, false);
        vocalClip.SetData(vocalsData, 0);
        return vocalClip;
    }

    void OnDestroy()
    {
        _worker?.Dispose();
    }
}