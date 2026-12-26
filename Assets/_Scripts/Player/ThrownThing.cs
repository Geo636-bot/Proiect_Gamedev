using System;
using UnityEngine;

// flies in an arc, always hits
public class ThrownThing : MonoBehaviour
{
    public const string StonePath = "World/ThrownStone"; // inside a Resources folder
    public const string FirePath = "World/FireBall";
    public const string LogPath = "World/ThrownLog";

    [SerializeField] private float speed = 16f;
    [SerializeField] private float arcHeight = 2.2f;
    [SerializeField] private float spin = 720f;
    [SerializeField] private Color chipColor = new Color(0.5f, 0.5f, 0.54f);
    [SerializeField] private int chipCount = 7;

    public static event Action<ThrownThing> Landed;

    public bool IsFire => burns > 0;
    public bool IsWeapon => damage > 0;

    private Monster target;
    private Vector3 start;
    private Vector3 end;
    private int damage;
    private int burns;
    private float duration;
    private float time;

    public static void Throw(string path, Vector3 from, Monster monster, int hitDamage, int hitBurns)
    {
        ThrownThing thing = ThrowAt(path, from, monster.transform.position + Vector3.up * 0.8f);
        thing.target = monster;
        thing.damage = hitDamage;
        thing.burns = hitBurns;
    }

    // only visual, does no damage
    public static ThrownThing ThrowAt(string path, Vector3 from, Vector3 to)
    {
        ThrownThing thing = Instantiate(Resources.Load<ThrownThing>(path), from, UnityEngine.Random.rotation);
        thing.start = from;
        thing.end = to;
        thing.duration = Mathf.Max(0.15f, Vector3.Distance(from, to) / thing.speed);
        return thing;
    }

    void Update()
    {
        bool isAlive = target != null && target.Health > 0;
        if (isAlive)
        {
            end = target.transform.position + Vector3.up * 0.8f;
        }

        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration);
        transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (arcHeight * Mathf.Sin(t * Mathf.PI));
        transform.Rotate(spin * Time.deltaTime, spin * 0.6f * Time.deltaTime, 0f);
        if (t < 1f)
        {
            return;
        }

        if (isAlive && IsFire)
        {
            target.TakeQuietDamage(damage); // does not make the monster angry
            target.Ignite(burns);
        }
        else if (isAlive)
        {
            target.TakeThrow(damage);
        }
        BurstEffect.Spawn(transform.position, chipColor, chipCount, 0.12f);
        Landed?.Invoke(this);
        Destroy(gameObject);
    }
}
