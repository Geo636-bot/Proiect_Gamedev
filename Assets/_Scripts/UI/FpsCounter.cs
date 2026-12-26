using TMPro;
using UnityEngine;

// frames per second in the corner
public class FpsCounter : MonoBehaviour
{
    private const string ResourcePath = "UI/FpsCounter";

    [SerializeField] private Canvas canvas;
    [SerializeField] private TMP_Text text;
    [SerializeField] private float interval = 0.5f;

    private int frames;
    private float startTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        DontDestroyOnLoad(Instantiate(Resources.Load<FpsCounter>(ResourcePath)).gameObject);
    }

    void Awake()
    {
        VideoSettings.ShowFps.Changed += Apply;
        Apply();
    }

    void OnDestroy()
    {
        VideoSettings.ShowFps.Changed -= Apply;
    }

    private void Apply()
    {
        canvas.enabled = VideoSettings.ShowFps.IsOn;
    }

    void Update()
    {
        frames++;
        float seconds = Time.unscaledTime - startTime;
        if (canvas.enabled && seconds >= interval)
        {
            text.text = Mathf.RoundToInt(frames / seconds) + " FPS";
        }
        if (seconds >= interval)
        {
            frames = 0;
            startTime = Time.unscaledTime;
        }
    }
}
