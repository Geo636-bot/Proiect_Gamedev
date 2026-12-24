using UnityEngine;

// hides a part of the HUD after a while
[RequireComponent(typeof(CanvasGroup))]
public class FadeOut : MonoBehaviour
{
    [SerializeField] private float delay = 15f;
    [SerializeField] private float duration = 1.5f;

    private CanvasGroup group;
    private float elapsed;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        group.alpha = 1f - Mathf.Clamp01((elapsed - delay) / duration);
        if (group.alpha <= 0f)
        {
            gameObject.SetActive(false);
        }
    }
}
