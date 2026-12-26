using TMPro;
using UnityEngine;

// shows damage as a jumping number
public class DamageNumber : MonoBehaviour
{
    private const string ResourcePath = "Effects/DamageNumber"; // inside a Resources folder

    [SerializeField] private TMP_Text text;
    [SerializeField] private float seconds = 0.75f;
    [SerializeField] private float gap = 0.3f; // above the body
    [SerializeField] private float height = 0.7f;
    [SerializeField] private float sideways = 0.5f;
    [SerializeField] private float towardsCamera = 4f; // so nothing hides it

    private Transform cameraTransform;
    private Vector3 start;
    private Vector3 drift;
    private float size;
    private float time;

    public static void Spawn(Bounds body, int amount, Color color, float size)
    {
        DamageNumber number = Instantiate(Resources.Load<DamageNumber>(ResourcePath));
        number.text.text = amount.ToString();
        number.text.color = color;
        number.cameraTransform = Camera.main.transform;
        // top of the body on the screen
        Vector3 up = number.cameraTransform.up;
        Vector3 half = body.extents;
        float top = half.x * Mathf.Abs(up.x) + half.y * Mathf.Abs(up.y) + half.z * Mathf.Abs(up.z);
        number.start = body.center + up * (top + number.gap);
        number.drift = number.cameraTransform.right * Random.Range(-number.sideways, number.sideways);
        number.size = size;
        number.Animate();
    }

    void LateUpdate()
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
        float up = 1f - (1f - t) * (1f - t);
        Vector3 place = start + cameraTransform.up * (height * up) + drift * up;
        transform.position = Vector3.MoveTowards(place, cameraTransform.position, towardsCamera);
        transform.rotation = cameraTransform.rotation;
        float pop = Mathf.Lerp(1.4f, 1f, Mathf.Clamp01(t * 5f)); // big at first
        transform.localScale = Vector3.one * (size * pop);
        text.alpha = Mathf.Clamp01((1f - t) * 3f);
    }
}
