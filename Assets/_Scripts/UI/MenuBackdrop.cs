using UnityEngine;

// main menu camera and sounds
public class MenuBackdrop : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float swayDistance = 0.35f;
    [SerializeField] private float swaySpeed = 0.22f;

    [Header("Sounds")]
    [SerializeField] private AudioSource music;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.061f;
    [SerializeField] private AudioSource fire;
    [SerializeField, Range(0f, 1f)] private float fireVolume = 0.35f;
    [SerializeField] private AudioSource ambience;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.35f;

    private Vector3 cameraPosition;

    void Awake()
    {
        cameraPosition = cameraTransform.localPosition;
    }

    void OnEnable()
    {
        GameSettings.Changed += ApplyVolumes;
        ApplyVolumes();
    }

    void OnDisable()
    {
        GameSettings.Changed -= ApplyVolumes;
    }

    void Update()
    {
        float time = Time.time * swaySpeed;
        Vector3 offset = new Vector3(Mathf.Sin(time), Mathf.Sin(time * 1.7f) * 0.35f, 0f) * swayDistance;
        cameraTransform.localPosition = cameraPosition + offset;
    }

    private void ApplyVolumes()
    {
        music.volume = musicVolume * GameSettings.MusicVolume;
        fire.volume = fireVolume * GameSettings.EffectsVolume;
        ambience.volume = ambienceVolume * GameSettings.EffectsVolume;
    }
}
