// ============================================================
// AudioManager — Procedural sound effects (no audio files needed)
// ============================================================
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    AudioSource src;

    // Cached clips
    AudioClip clipHit, clipHurt, clipPickup, clipLevelUp, clipShop;

    void Awake()
    {
        Instance = this;
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.volume = 0.3f;

        clipHit = GenTone(0.08f, 800f, 400f);
        clipHurt = GenTone(0.15f, 200f, 100f);
        clipPickup = GenTone(0.1f, 600f, 900f);
        clipLevelUp = GenArpeggio(0.3f, new float[] { 400f, 500f, 600f, 800f });
        clipShop = GenTone(0.12f, 500f, 700f);
    }

    public static void PlayHit() { if (Instance != null) Instance.src.PlayOneShot(Instance.clipHit); }
    public static void PlayHurt() { if (Instance != null) Instance.src.PlayOneShot(Instance.clipHurt); }
    public static void PlayPickup() { if (Instance != null) Instance.src.PlayOneShot(Instance.clipPickup); }
    public static void PlayLevelUp() { if (Instance != null) Instance.src.PlayOneShot(Instance.clipLevelUp); }
    public static void PlayShop() { if (Instance != null) Instance.src.PlayOneShot(Instance.clipShop); }

    AudioClip GenTone(float duration, float freqStart, float freqEnd)
    {
        int samples = Mathf.CeilToInt(44100 * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(freqStart, freqEnd, t);
            float env = 1f - t; // linear decay
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * i / 44100f) * env * 0.5f;
        }
        var clip = AudioClip.Create("sfx", samples, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip GenArpeggio(float duration, float[] freqs)
    {
        int samples = Mathf.CeilToInt(44100 * duration);
        float[] data = new float[samples];
        int noteLen = samples / freqs.Length;
        for (int i = 0; i < samples; i++)
        {
            int noteIdx = Mathf.Min(i / noteLen, freqs.Length - 1);
            float noteT = (float)(i % noteLen) / noteLen;
            float env = 1f - noteT * 0.5f;
            data[i] = Mathf.Sin(2f * Mathf.PI * freqs[noteIdx] * i / 44100f) * env * 0.4f;
        }
        var clip = AudioClip.Create("arp", samples, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }
}
