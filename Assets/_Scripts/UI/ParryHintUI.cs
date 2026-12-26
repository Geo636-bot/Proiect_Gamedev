using UnityEngine;

// shows when to press parry
public class ParryHintUI : MonoBehaviour
{
    private const string ResourcePath = "Effects/ParryHint"; // inside a Resources folder

    [SerializeField] private Transform content;
    [SerializeField] private SpriteRenderer icon;
    [SerializeField, Min(1)] private int lessons = 4; // parries until it stays away
    [SerializeField] private float lightTime = 0.22f; // seconds before the jump
    [SerializeField] private float height = 1.9f;
    [SerializeField] private float towardsCamera = 4f;
    [SerializeField] private float waitSize = 0.6f;
    [SerializeField] private float pressSize = 1f;
    [SerializeField] private Color waitColor = new Color(0.6f, 0.6f, 0.6f, 0.75f);

    private PlayerGear gear;
    private PlayerParry parry;
    private Transform cameraTransform;
    private int parries;

    public static void Create(GameObject player)
    {
        ParryHintUI hint = Instantiate(Resources.Load<ParryHintUI>(ResourcePath));
        hint.gear = player.GetComponent<PlayerGear>();
        hint.parry = player.GetComponent<PlayerParry>();
        hint.parry.Parried += hint.OnParried;
        hint.cameraTransform = Camera.main.transform;
    }

    void OnDestroy()
    {
        if (parry != null)
        {
            parry.Parried -= OnParried;
        }
    }

    private void OnParried(Monster monster)
    {
        parries++;
    }

    void LateUpdate()
    {
        bool isShown = parries < lessons && gear.HasShield && Monster.Alive.Exists(monster => monster.IsAttackingPlayer);
        if (content.gameObject.activeSelf != isShown)
        {
            content.gameObject.SetActive(isShown);
        }
        if (!isShown)
        {
            return;
        }

        bool isNow = Monster.Alive.Exists(monster => monster.IsAttackingPlayer && monster.IsParryTime(lightTime));
        Vector3 place = parry.transform.position + cameraTransform.up * height;
        transform.position = Vector3.MoveTowards(place, cameraTransform.position, towardsCamera);
        transform.rotation = cameraTransform.rotation;
        float size = isNow ? pressSize : waitSize;
        content.localScale = Vector3.one * Mathf.MoveTowards(content.localScale.x, size, 6f * Time.deltaTime);
        icon.color = isNow ? Color.white : waitColor;
    }
}
