using System;
using System.Collections.Generic;
using UnityEngine;

public enum DisplayMode
{
    Fullscreen,
    Borderless,
    Windowed
}

// screen options, saved between runs
public static class VideoSettings
{
    private const string ModeKey = "Video.Mode";
    private const string WidthKey = "Video.Width";
    private const string HeightKey = "Video.Height";
    private const string HertzKey = "Video.Hertz";

    public static readonly SavedOption VSync = new SavedOption("Video.VSync", 1); // 2 means every second frame
    public static readonly SavedOption FpsLimit = new SavedOption("Video.FpsLimit", 0); // 0 means no limit
    public static readonly SavedOption ShowFps = new SavedOption("Video.ShowFps", 0);
    public static readonly SavedOption CameraShake = new SavedOption("Video.CameraShake", 1);

    public static DisplayMode Mode => (DisplayMode)PlayerPrefs.GetInt(ModeKey, (int)DisplayMode.Borderless);
    public static Vector2Int Resolution => new Vector2Int(
        PlayerPrefs.GetInt(WidthKey, Monitor.width), PlayerPrefs.GetInt(HeightKey, Monitor.height));
    public static int Hertz => PlayerPrefs.GetInt(HertzKey, MonitorHertz);

    public static DisplayInfo Monitor => Screen.mainWindowDisplayInfo;
    public static int MonitorHertz => Mathf.RoundToInt((float)Monitor.refreshRate.value);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        if (Application.isEditor)
        {
            return;
        }

        VSync.Changed += ApplyFrameRate;
        FpsLimit.Changed += ApplyFrameRate;
        ApplyScreen();
        ApplyFrameRate();
    }

    public static void SetScreen(DisplayMode mode, Vector2Int resolution, int hertz)
    {
        PlayerPrefs.SetInt(ModeKey, (int)mode);
        PlayerPrefs.SetInt(WidthKey, resolution.x);
        PlayerPrefs.SetInt(HeightKey, resolution.y);
        PlayerPrefs.SetInt(HertzKey, hertz);
        if (!Application.isEditor)
        {
            ApplyScreen();
        }
    }

    private static void ApplyScreen()
    {
        if (Monitor.width <= 0)
        {
            return; // no screen found
        }

        Vector2Int size = Resolution;
        switch (Mode)
        {
            case DisplayMode.Fullscreen:
                Screen.SetResolution(size.x, size.y, FullScreenMode.ExclusiveFullScreen, FindRate(size, Hertz));
                break;
            case DisplayMode.Borderless:
                // always uses the monitor resolution
                Screen.SetResolution(Monitor.width, Monitor.height, FullScreenMode.FullScreenWindow);
                break;
            default:
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                break;
        }
    }

    private static void ApplyFrameRate()
    {
        QualitySettings.vSyncCount = VSync.Value;
        Application.targetFrameRate = !VSync.IsOn && FpsLimit.IsOn ? FpsLimit.Value : -1;
    }

    // smallest first
    public static List<Vector2Int> GetResolutions()
    {
        List<Vector2Int> sizes = new List<Vector2Int>();
        foreach (Resolution option in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(option.width, option.height);
            if (size.x >= 1024 && size.y >= 600 && !sizes.Contains(size))
            {
                sizes.Add(size);
            }
        }
        if (!sizes.Contains(Resolution))
        {
            sizes.Add(Resolution);
        }
        sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return sizes;
    }

    // slowest first
    public static List<int> GetHertz(Vector2Int size)
    {
        List<int> rates = new List<int>();
        foreach (Resolution option in Screen.resolutions)
        {
            int rate = Mathf.RoundToInt((float)option.refreshRateRatio.value);
            if (option.width == size.x && option.height == size.y && !rates.Contains(rate))
            {
                rates.Add(rate);
            }
        }
        if (rates.Count == 0)
        {
            rates.Add(MonitorHertz);
        }
        rates.Sort();
        return rates;
    }

    // finds the closest real refresh rate
    private static RefreshRate FindRate(Vector2Int size, int hertz)
    {
        RefreshRate best = Monitor.refreshRate;
        double closest = double.MaxValue;
        foreach (Resolution option in Screen.resolutions)
        {
            double distance = Math.Abs(option.refreshRateRatio.value - hertz);
            if (option.width == size.x && option.height == size.y && distance < closest)
            {
                closest = distance;
                best = option.refreshRateRatio;
            }
        }
        return best;
    }
}
