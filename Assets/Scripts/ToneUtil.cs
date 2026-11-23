using UnityEngine;

/// <summary>
/// Makes simple musical tones in code, so the piano and tuning panel need no sound files.
/// </summary>
public static class ToneUtil
{
    public static AudioClip Make(string clipName, float frequency, float seconds = 0.6f)
    {
        const int rate = 44100;
        int samples = Mathf.CeilToInt(rate * seconds);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / rate;
            float envelope = Mathf.Exp(-t * 4f) * Mathf.Min(1f, t * 200f);
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t)
                       + 0.3f * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t);
            data[i] = tone * 0.35f * envelope;
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 0.8f)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, position, volume);
    }
}
