using System;
using UnityEngine;

// volume settings, saved between runs
public static class GameSettings
{
    private const string MasterKey = "Volume.Master";
    private const string MusicKey = "Volume.Music";
    private const string EffectsKey = "Volume.Effects";

    public static event Action Changed;

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(MasterKey, 1f);
        set => Save(MasterKey, value);
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 1f);
        set => Save(MusicKey, value);
    }

    public static float EffectsVolume
    {
        get => PlayerPrefs.GetFloat(EffectsKey, 1f);
        set => Save(EffectsKey, value);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        AudioListener.volume = MasterVolume;
    }

    private static void Save(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        Apply();
        Changed?.Invoke();
    }
}
