using UnityEngine;

// hit effect, ignores slow motion
public class ImpactEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private SpriteRenderer flash;
    [SerializeField] private SpriteRenderer ring;
    [SerializeField] private Light glow;
    [SerializeField] private int sparkCount = 34;
    [SerializeField] private float flashSize = 2.6f;
    [SerializeField] private float ringSize = 4.5f;
    [SerializeField] private float glowIntensity = 8f;
    [SerializeField] private float flashTime = 0.16f;
    [SerializeField] private float ringTime = 0.38f;
    [SerializeField] private float lifetime = 1.2f;

    private float size;
    private float elapsed;
    private float flashAngle;
    private Transform cameraTransform;

    public void Play(float effectSize)
    {
        size = effectSize;
        cameraTransform = Camera.main.transform;
        flashAngle = Random.Range(0f, 90f);
        ring.enabled = size > 0.5f;
        sparks.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, size);
        sparks.Emit(Mathf.RoundToInt(sparkCount * size));
        Animate();
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }
        Animate();
    }

    private void Animate()
    {
        float f = Mathf.Clamp01(elapsed / flashTime);
        flash.transform.rotation = cameraTransform.rotation * Quaternion.Euler(0f, 0f, flashAngle);
        flash.transform.localScale = Vector3.one * (flashSize * size * Mathf.Lerp(1f, 0.3f, f));
        SetAlpha(flash, 1f - f);
        glow.intensity = glowIntensity * size * (1f - f);

        float r = Mathf.Clamp01(elapsed / ringTime);
        float easeOut = 1f - (1f - r) * (1f - r) * (1f - r);
        ring.transform.localScale = Vector3.one * (ringSize * size * easeOut);
        SetAlpha(ring, 1f - r);
    }

    private static void SetAlpha(SpriteRenderer sprite, float alpha)
    {
        Color color = sprite.color;
        color.a = alpha;
        sprite.color = color;
    }
}
