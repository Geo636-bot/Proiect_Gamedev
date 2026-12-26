using TMPro;
using UnityEngine;

// gained item flying to the player
public class GainPopup : MonoBehaviour
{
    private const string ResourcePath = "Effects/GainPopup"; // inside a Resources folder

    [SerializeField] private SpriteRenderer icon;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private float riseHeight = 1.5f;
    [SerializeField] private float riseSeconds = 0.32f;
    [SerializeField] private float flySeconds = 0.28f;
    [SerializeField] private float towardsCamera = 4.5f; // so trees cannot hide it

    private Transform player;
    private Transform cameraTransform;
    private Vector3 start;
    private float time;

    public static void Spawn(ItemData item, int amount, Vector3 position, Transform target)
    {
        GainPopup popup = Instantiate(Resources.Load<GainPopup>(ResourcePath));
        popup.icon.sprite = item.Icon;
        popup.amountText.text = $"+{amount}";
        popup.player = target;
        popup.cameraTransform = Camera.main.transform;
        popup.start = position;
        popup.Animate();
    }

    void LateUpdate()
    {
        time += Time.deltaTime;
        if (time >= riseSeconds + flySeconds || player == null)
        {
            Destroy(gameObject);
            return;
        }
        Animate();
    }

    private void Animate()
    {
        float rise = Mathf.Clamp01(time / riseSeconds);
        float fly = Mathf.Clamp01((time - riseSeconds) / flySeconds);
        Vector3 top = start + Vector3.up * (riseHeight * (1f - (1f - rise) * (1f - rise)));
        Vector3 place = Vector3.Lerp(top, player.position, fly * fly);
        transform.position = Vector3.MoveTowards(place, cameraTransform.position, towardsCamera);
        transform.rotation = cameraTransform.rotation;
        float pop = Mathf.Min(1f, rise * 2.5f) * (1f + 0.35f * Mathf.Sin(rise * Mathf.PI));
        transform.localScale = Vector3.one * (pop * Mathf.Lerp(1f, 0.35f, fly));
    }
}
