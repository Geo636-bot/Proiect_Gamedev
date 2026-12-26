using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// a built piece on one cell
public class Structure : MonoBehaviour
{
    [SerializeField] private PieceData data;
    [SerializeField] private Color chipColor = new Color(0.45f, 0.29f, 0.17f);
    [SerializeField] protected Transform model;

    [Header("Feedback")]
    [SerializeField] private float shakeAngle = 6f;
    [SerializeField] private float shakeTime = 0.2f;
    [SerializeField] private float riseTime = 0.16f;

    public static event Action<Structure> Hit;
    public static event Action<Structure> Broken;
    public static readonly List<Structure> All = new List<Structure>();

    public PieceData Data => data;
    public PieceKind Kind => data.Kind;
    public bool IsStone => data.Kind == PieceKind.Stone;
    public Vector2Int Cell { get; private set; }
    public float Health { get; private set; }
    public float MaxHealth { get; private set; }
    public virtual bool Blocks => true;
    public virtual bool IsOpen => false;
    // 0 is whole, 2 almost gone
    public int DamageState => Health > MaxHealth * 0.67f ? 0 : Health > MaxHealth * 0.34f ? 1 : 2;
    // materials left in it
    public int Worth => DamageState == 0 ? data.Price : DamageState == 1 ? data.Price / 2 : 0;
    // not right after a hit
    public bool CanChange => Time.time >= lastHitTime + 2.5f;

    protected int Sides { get; private set; } // bits for north, east, south, west

    private float lastHitTime = -10f;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public void Place(Vector2Int cell, float delay)
    {
        Cell = cell;
        MaxHealth = data.Health * MonsterSpawner.DamageFactor;
        Health = MaxHealth;
        BaseGrid.Current.Set(cell, this);
        ShowModel();
        StartCoroutine(Rise(delay));
    }

    // from a saved game
    public void Restore(Vector2Int cell, float healthShare)
    {
        Place(cell, 0f);
        Health = MaxHealth * healthShare;
        ShowModel();
    }

    // pieces get stronger every night
    public void Strengthen(float newMaxHealth)
    {
        Health *= newMaxHealth / MaxHealth;
        MaxHealth = newMaxHealth;
    }

    // joins walls to their neighbours
    public void Connect(int sides)
    {
        if (sides != Sides)
        {
            Sides = sides;
            ShowModel();
        }
    }

    protected virtual void ShowModel()
    {
    }

    public void TakeDamage(float amount)
    {
        if (Health <= 0f)
        {
            return;
        }

        lastHitTime = Time.time;
        int oldState = DamageState;
        Health -= amount;
        if (Health <= 0f)
        {
            BurstEffect.Spawn(transform.position + Vector3.up * 0.7f, chipColor, 20, 0.24f);
            Broken?.Invoke(this);
            Remove();
            return;
        }

        BurstEffect.Spawn(transform.position + Vector3.up * 0.8f, chipColor, 7, 0.16f);
        Hit?.Invoke(this);
        if (DamageState != oldState)
        {
            ShowModel();
        }
        StopAllCoroutines();
        StartCoroutine(Shake());
    }

    public void Repair()
    {
        Health = MaxHealth;
        ShowModel();
        StopAllCoroutines();
        StartCoroutine(Shake());
    }

    // player hit, does no damage
    public void Scratch(Vector3 point)
    {
        BurstEffect.Spawn(point, chipColor, 4, 0.12f);
    }

    public void Remove()
    {
        Health = 0f;
        BaseGrid.Current.Clear(Cell, this);
        Destroy(gameObject);
    }

    private IEnumerator Shake()
    {
        for (float time = 0f; time < shakeTime; time += Time.deltaTime)
        {
            float angle = Mathf.Sin(time * 50f) * shakeAngle * (1f - time / shakeTime);
            model.localRotation = Quaternion.Euler(angle, 0f, angle);
            yield return null;
        }
        model.localRotation = Quaternion.identity;
        model.localPosition = Vector3.zero;
    }

    // rises up, but already blocks
    private IEnumerator Rise(float delay)
    {
        model.localPosition = Vector3.down * 1.8f;
        yield return new WaitForSeconds(delay);
        BurstEffect.Spawn(transform.position + Vector3.up * 0.15f, new Color(0.42f, 0.38f, 0.3f), 4, 0.16f);
        for (float time = 0f; time < riseTime; time += Time.deltaTime)
        {
            float left = 1f - time / riseTime;
            model.localPosition = Vector3.down * (1.4f * left * left);
            yield return null;
        }
        model.localPosition = Vector3.zero;
    }
}
