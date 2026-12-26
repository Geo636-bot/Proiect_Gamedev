using UnityEngine;

// red wave when monsters hear you
public class NoiseRing : MonoBehaviour
{
    private const string ResourcePath = "Effects/NoiseRing"; // inside a Resources folder

    [SerializeField] private SpriteRenderer ring;
    [SerializeField] private float size = 7f;
    [SerializeField] private float seconds = 0.6f;

    private float time;

    public static void Spawn(Vector3 position)
    {
        position.y = 0.08f; // just above the ground
        Instantiate(Resources.Load<NoiseRing>(ResourcePath), position, Quaternion.identity);
    }

    void Awake()
    {
        Animate();
    }

    void Update()
    {
        time += Time.deltaTime;
        if (time >= seconds)
        {
            Destroy(gameObject);
            return;
        }
        Animate();
    }

    private void Animate()
    {
        float t = time / seconds;
        ring.transform.localScale = Vector3.one * (size * (1f - (1f - t) * (1f - t)));
        Color color = ring.color;
        color.a = 1f - t;
        ring.color = color;
    }
}
