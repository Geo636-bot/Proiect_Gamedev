using UnityEngine;
using UnityEngine.UI;

// volume page of the settings
public class SoundSettingsUI : MonoBehaviour
{
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;

    void Awake()
    {
        masterSlider.onValueChanged.AddListener(SetMaster);
        musicSlider.onValueChanged.AddListener(SetMusic);
        effectsSlider.onValueChanged.AddListener(SetEffects);
    }

    void OnDestroy()
    {
        masterSlider.onValueChanged.RemoveListener(SetMaster);
        musicSlider.onValueChanged.RemoveListener(SetMusic);
        effectsSlider.onValueChanged.RemoveListener(SetEffects);
    }

    void OnEnable()
    {
        masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        effectsSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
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
}
