using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// display page of the settings
public class DisplaySettingsUI : MonoBehaviour
{
    private static readonly string[] ModeNames = { "Fullscreen", "Borderless", "Windowed" };
    private static readonly string[] VSyncNames = { "Off", "On", "Half" };
    private static readonly string[] OnOff = { "Off", "On" };
    private static readonly int[] Limits = { 30, 60, 90, 120, 144, 165, 180, 240, 360, 0 };

    [SerializeField] private OptionRowUI modeRow;
    [SerializeField] private OptionRowUI resolutionRow;
    [SerializeField] private OptionRowUI hertzRow;
    [SerializeField] private OptionRowUI vSyncRow;
    [SerializeField] private OptionRowUI limitRow;
    [SerializeField] private OptionRowUI fpsRow;
    [SerializeField] private OptionRowUI shakeRow;
    [SerializeField] private Button applyButton;

    // chosen, but not applied yet
    private DisplayMode mode;
    private Vector2Int resolution;
    private int hertz;

    void Awake()
    {
        applyButton.onClick.AddListener(Apply);
    }

    void OnDestroy()
    {
        applyButton.onClick.RemoveListener(Apply);
    }

    void OnEnable()
    {
        mode = VideoSettings.Mode;
        resolution = VideoSettings.Resolution;
        hertz = VideoSettings.Hertz;
        ShowScreen();
        ShowFrameRate();
        fpsRow.Setup(OnOff, VideoSettings.ShowFps.Value, index => VideoSettings.ShowFps.Value = index);
        shakeRow.Setup(OnOff, VideoSettings.CameraShake.Value, index => VideoSettings.CameraShake.Value = index);
    }

    private void Apply()
    {
        VideoSettings.SetScreen(mode, resolution, hertz);
    }

    private void ShowScreen()
    {
        modeRow.Setup(ModeNames, (int)mode, index =>
        {
            mode = (DisplayMode)index;
            ShowScreen();
        });
        ShowResolution();
        ShowHertz();
    }

    // borderless always uses desktop size
    private void ShowResolution()
    {
        if (mode == DisplayMode.Borderless)
        {
            resolution = new Vector2Int(VideoSettings.Monitor.width, VideoSettings.Monitor.height);
        }
        List<Vector2Int> sizes = VideoSettings.GetResolutions();
        string[] names = sizes.ConvertAll(size => $"{size.x} x {size.y}").ToArray();
        resolutionRow.Setup(names, sizes.IndexOf(resolution), index =>
        {
            resolution = sizes[index];
            if (mode == DisplayMode.Borderless)
            {
                mode = DisplayMode.Fullscreen;
            }
            ShowScreen();
        });
    }

    private void ShowHertz()
    {
        List<int> rates = VideoSettings.GetHertz(resolution);
        if (mode != DisplayMode.Fullscreen)
        {
            hertz = VideoSettings.MonitorHertz;
        }
        if (!rates.Contains(hertz))
        {
            hertz = rates[rates.Count - 1];
        }
        string[] names = rates.ConvertAll(rate => $"{rate} Hz").ToArray();
        hertzRow.Setup(names, rates.IndexOf(hertz), index =>
        {
            hertz = rates[index];
            mode = DisplayMode.Fullscreen;
            ShowScreen();
        });
    }

    private void ShowFrameRate()
    {
        vSyncRow.Setup(VSyncNames, VideoSettings.VSync.Value, index =>
        {
            VideoSettings.VSync.Value = index;
            ShowFrameRate();
        });
        if (VideoSettings.VSync.IsOn)
        {
            limitRow.Lock("VSync");
            return;
        }
        string[] names = Array.ConvertAll(Limits, limit => limit > 0 ? limit.ToString() : "No limit");
        limitRow.Setup(names, Array.IndexOf(Limits, VideoSettings.FpsLimit.Value), index => VideoSettings.FpsLimit.Value = Limits[index]);
    }
}
