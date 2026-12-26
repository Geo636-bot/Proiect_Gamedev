using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// blocks monsters with the shield
[RequireComponent(typeof(PlayerGear), typeof(PlayerModes))]
public class PlayerParry : MonoBehaviour
{
    private const string SlashPath = "Player/Slash"; // inside a Resources folder

    [SerializeField] private float window = 0.3f;
    [SerializeField] private float missCooldown = 0.7f;
    [SerializeField] private float aimRange = 6f;

    [Header("Guard pose")]
    [SerializeField] private Vector3 guardPosition = new Vector3(0f, 0.15f, 0.85f);
    [SerializeField] private float guardSize = 1.35f;
    [SerializeField] private float guardRange = 1.3f;
    [SerializeField] private float guardArc = 110f;

    public bool IsGuarding => Time.time < windowEndTime;

    public static event Action ShieldMissing;

    public event Action Started;
    public event Action<Monster> Parried;

    private PlayerGear gear;
    private PlayerMovement movement;
    private PlayerAttack attack;
    private PlayerModes modes;
    private PlayerGatherer gatherer;
    private SlashEffect slashPrefab;
    private Vector3 restPosition;
    private float windowEndTime;
    private float nextParryTime;

    void Awake()
    {
        gear = GetComponent<PlayerGear>();
        movement = GetComponent<PlayerMovement>();
        attack = GetComponent<PlayerAttack>();
        modes = GetComponent<PlayerModes>();
        gatherer = GetComponent<PlayerGatherer>();
        slashPrefab = Resources.Load<SlashEffect>(SlashPath);
        restPosition = gear.Shield.localPosition;
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool clicked = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame && !overUI;
        bool pressed = Gamepad.current != null && Gamepad.current.leftTrigger.wasPressedThisFrame;
        if (clicked || pressed)
        {
            StartParry();
        }
    }

    public void StartParry()
    {
        if (Time.time < nextParryTime)
        {
            return;
        }

        // in build mode only when attacked
        bool isAttacked = Monster.Alive.Exists(monster => monster.IsAttackingPlayer);
        if (modes.UsesMouse && !isAttacked)
        {
            return;
        }
        if (!gear.HasShield)
        {
            ShieldMissing?.Invoke();
            return;
        }
        gatherer.StopWorking();
        FaceClosestMonster(out Vector3 direction);

        windowEndTime = Time.time + window;
        nextParryTime = Time.time + missCooldown;
        Started?.Invoke();

        Instantiate(slashPrefab, transform.position, Quaternion.LookRotation(direction)).Play(guardRange, guardArc);
        StopAllCoroutines();
        StartCoroutine(Guard(gear.Shield));
    }

    // called when a monster hits
    public bool TryParry(Monster monster)
    {
        if (!IsGuarding)
        {
            return false;
        }

        // ready again at once
        windowEndTime = Time.time + window;
        nextParryTime = 0f;
        attack.ResetCooldown();
        movement.Face(monster.transform.position - transform.position);
        Parried?.Invoke(monster);
        return true;
    }

    private void FaceClosestMonster(out Vector3 direction)
    {
        float closest = aimRange * aimRange;
        direction = transform.forward;
        bool hasFound = false;
        foreach (Monster monster in Monster.Alive)
        {
            Vector3 toMonster = monster.transform.position - transform.position;
            toMonster.y = 0f;
            // attackers count as closer
            float distance = toMonster.sqrMagnitude * (monster.IsAttackingPlayer ? 0.1f : 1f);
            if (distance < closest)
            {
                closest = distance;
                direction = toMonster;
                hasFound = true;
            }
        }
        if (hasFound)
        {
            movement.Face(direction);
        }
    }

    // raises the shield and lowers it
    private IEnumerator Guard(Transform shield)
    {
        float raised = 0f;
        do
        {
            raised = Mathf.MoveTowards(raised, IsGuarding ? 1f : 0f, Time.deltaTime / (IsGuarding ? 0.06f : 0.18f));
            shield.localPosition = Vector3.Lerp(restPosition, guardPosition, raised);
            shield.localScale = Vector3.one * Mathf.Lerp(1f, guardSize, raised);
            yield return null;
        }
        while (raised > 0f);
    }
}
