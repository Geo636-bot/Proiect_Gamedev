using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// settings screen shared by the main menu and the pause menu
// it is one prefab (_Prefabs/Resources/UI/SettingsPanel)
public class SettingsPanel : MonoBehaviour
{
    // path inside a Resources folder, used by the pause menu (it is built from code, so it has no Inspector references)
    public const string ResourcePath = "UI/SettingsPanel";

    [SerializeField] private Button backButton;

    [Header("Settings")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;
    [SerializeField] private Toggle fullscreenToggle;

    public event Action Closed;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        backButton.onClick.AddListener(Close);
        masterSlider.onValueChanged.AddListener(SetMaster);
        musicSlider.onValueChanged.AddListener(SetMusic);
        effectsSlider.onValueChanged.AddListener(SetEffects);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    void OnDestroy()
    {
        backButton.onClick.RemoveListener(Close);
        masterSlider.onValueChanged.RemoveListener(SetMaster);
        musicSlider.onValueChanged.RemoveListener(SetMusic);
        effectsSlider.onValueChanged.RemoveListener(SetEffects);
        fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
    }

    void OnEnable()
    {
        masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        effectsSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
        fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // on top of the other UI
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(masterSlider.gameObject);
        }
    }

    public void Close()
    {
        if (!gameObject.activeSelf)
        {
            return;
        }
        PlayerPrefs.Save();
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    // makes a closed copy of the prefab under the given canvas (null if the prefab is missing)
    public static SettingsPanel CreateFromResources(Transform parent)
    {
        SettingsPanel prefab = Resources.Load<SettingsPanel>(ResourcePath);
        if (prefab == null)
        {
            return null;
        }

        SettingsPanel panel = Instantiate(prefab, parent, false);
        panel.gameObject.SetActive(false);
        return panel;
    }

    public static bool ExistsInResources()
    {
        return Resources.Load<SettingsPanel>(ResourcePath) != null;
    }

    private static void SetMaster(float value)
    {
        GameSettings.MasterVolume = value;
    }

    private static void SetMusic(float value)
    {
        GameSettings.MusicVolume = value;
    }

    private static void SetEffects(float value)
    {
        GameSettings.EffectsVolume = value;
    }

    private static void SetFullscreen(bool value)
    {
        Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }
}
