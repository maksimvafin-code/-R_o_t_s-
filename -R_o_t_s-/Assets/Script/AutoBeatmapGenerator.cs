using System.Collections.Generic;
using UnityEngine;

public class AutoBeatmapGenerator : MonoBehaviour
{
    public static List<NoteData> GenerateBeatmap(AudioClip clip, float sensitivity = 1.15f)
    {
        List<NoteData> notes = new List<NoteData>();

        float[] samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        int sampleRate = clip.frequency;
        float chunkTime = 0.05f;
        int chunkSize = Mathf.FloorToInt(sampleRate * chunkTime);
        int numChunks = samples.Length / chunkSize;

        float[] vocalEnergies = new float[numChunks];
        float lastSample = 0f;

        for (int c = 0; c < numChunks; c++)
        {
            float energy = 0f;
            int startIndex = c * chunkSize;
            for (int i = 0; i < chunkSize; i++)
            {
                float currentSample = samples[startIndex + i];
                float amplitude = Mathf.Abs(currentSample);
                float difference = Mathf.Abs(currentSample - lastSample);
                energy += amplitude + (difference * 0.5f);
                lastSample = currentSample;
            }
            vocalEnergies[c] = energy / chunkSize;
        }

        int windowSize = 20;
        float lastNoteTime = -1f;
        float minNoteInterval = 0.15f;

        NoteData currentHold = null; // Для сборки протяжной ноты

        for (int c = windowSize; c < numChunks - windowSize; c++)
        {
            float localAverage = 0f;
            for (int w = -windowSize; w < windowSize; w++)
                localAverage += vocalEnergies[c + w];

            localAverage /= (windowSize * 2);

            float currentEnergy = vocalEnergies[c];
            float currentTime = (float)c * chunkTime;

            // Если голос звучит громко
            if (currentEnergy > localAverage * sensitivity && currentEnergy > 0.01f)
            {
                if (currentHold == null)
                {
                    // Начинаем новую ноту
                    if (lastNoteTime > 0 && currentTime - lastNoteTime < minNoteInterval) continue;

                    currentHold = new NoteData();
                    currentHold.hitTime = currentTime;
                    currentHold.lane = Random.Range(0, 5);
                    currentHold.isHold = false;
                    currentHold.holdDuration = 0f;
                    lastNoteTime = currentTime;
                }
                else
                {
                    // Если голос продолжается, делаем ноту протяжной
                    currentHold.isHold = true;
                    currentHold.holdDuration = currentTime - currentHold.hitTime;
                }
            }
            else
            {
                // Голос замолчал - сохраняем ноту, если она была
                if (currentHold != null)
                {
                    notes.Add(currentHold);
                    currentHold = null;
                }
            }
        }

        Debug.Log($"✨ Сгенерировано {notes.Count} нот (включая протяжные).");
        return notes;
    }
}