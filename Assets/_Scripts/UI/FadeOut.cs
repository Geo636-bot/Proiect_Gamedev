using UnityEngine;

// fades out the key list
[RequireComponent(typeof(CanvasGroup))]
public class FadeOut : MonoBehaviour
{
    [SerializeField] private float delay = 15f;
    [SerializeField] private float duration = 1.5f;

    private CanvasGroup group;
    private PauseMenuController pauseMenu;
    private float elapsed;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
    }

    void Start()
    {
        pauseMenu = FindAnyObjectByType<PauseMenuController>();
    }

    void Update()
    {
        if (pauseMenu != null && pauseMenu.ShowsPauseCard)
        {
            transform.SetAsLastSibling(); // above the dark background
            group.alpha = 1f;
            return;
        }

        elapsed += Time.deltaTime;
        group.alpha = 1f - Mathf.Clamp01((elapsed - delay) / duration);
    }
}
