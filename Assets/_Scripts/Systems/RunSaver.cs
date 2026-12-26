using System;
using System.Collections;
using System.Linq;
using UnityEngine;

// saves the run, never at night
public class RunSaver : MonoBehaviour
{
    [SerializeField] private float morningDelay = 2.5f; // seconds until everything grows back

    public static RunSaver Current { get; private set; }

    public static event Action Saved;

    private GameObject player;
    private PlayerInventory inventory;
    private PlayerHealth health;
    private PlayerHunger hunger;
    private DayNightCycle cycle;
    private SurvivalGoal goal;
    private GreatFire fire;
    private MonsterSpawner spawner;
    private WorldGenerator world;

    void Awake()
    {
        Current = this;
    }

    public void Initialize(GameObject targetPlayer, DayNightCycle targetCycle, SurvivalGoal targetGoal, GreatFire targetFire,
        MonsterSpawner targetSpawner)
    {
        player = targetPlayer;
        inventory = player.GetComponent<PlayerInventory>();
        health = player.GetComponent<PlayerHealth>();
        hunger = player.GetComponent<PlayerHunger>();
        cycle = targetCycle;
        goal = targetGoal;
        fire = targetFire;
        spawner = targetSpawner;
        world = FindAnyObjectByType<WorldGenerator>();
        cycle.DayStarted += OnDayStarted;
        cycle.PhaseChanged += OnPhaseChanged;
        goal.Ended += OnEnded;
    }

    void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
        if (cycle != null)
        {
            cycle.DayStarted -= OnDayStarted;
            cycle.PhaseChanged -= OnPhaseChanged;
        }
        if (goal != null)
        {
            goal.Ended -= OnEnded;
        }
    }

    private void OnDayStarted()
    {
        StartCoroutine(SaveInTheMorning());
    }

    private IEnumerator SaveInTheMorning()
    {
        yield return new WaitForSeconds(morningDelay);
        TrySave();
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase == DayPhase.Dusk && !goal.HasEnded)
        {
            Save();
        }
    }

    private void OnEnded(DeathCause cause)
    {
        RunSave.Delete();
    }

    void OnApplicationQuit()
    {
        TrySave();
    }

    public void TrySave()
    {
        if (!cycle.IsDark && !goal.HasEnded && !health.IsDead)
        {
            Save();
        }
    }

    private void Save()
    {
        if (MonsterSpawner.IsBossAlive)
        {
            return; // boss night is not over
        }
        spawner.DropWaitingLoot();
        RunSave save = new RunSave
        {
            day = cycle.CurrentDay,
            time = cycle.TimeOfDay,
            nights = goal.NightsSurvived,
            isNewBest = goal.IsNewBest,
            player = player.transform.position,
            health = health.Current,
            hunger = hunger.CurrentHunger,
            slots = Enumerable.Range(0, PlayerInventory.SlotCount).Select(i => Pack(inventory.GetSlot(i))).ToArray(),
            tools = inventory.Tools.Select(tool => tool.Type).ToArray(),
            fuel = fire.Fire.Fuel,
            hasFireSaved = fire.HasSaved,
            things = world.Export(),
            pieces = Structure.All.Select(piece => new RunSave.Piece
            {
                kind = piece.Kind, cell = piece.Cell, health = piece.Health / piece.MaxHealth
            }).ToArray(),
            drops = FindObjectsByType<ItemPickup>().Where(drop => !drop.Stack.IsEmpty).Select(drop => new RunSave.Drop
            {
                type = drop.Stack.Item.Type, count = drop.Stack.Count, position = drop.transform.position, isPulled = drop.IsPulled
            }).ToArray(),
            loot = FindObjectsByType<BossLoot>().Select(drop => new RunSave.Drop
            {
                type = drop.Type, count = 1, position = drop.transform.position
            }).ToArray()
        };
        if (save.Write())
        {
            Saved?.Invoke();
        }
    }

    private static RunSave.Stack Pack(ItemStack stack)
    {
        return stack.IsEmpty ? default : new RunSave.Stack { type = stack.Item.Type, count = stack.Count };
    }

    // call before HUD and world start
    public void Restore(RunSave save)
    {
        cycle.Restore(save.day, save.time);
        goal.Restore(save.nights, save.isNewBest);
        spawner.Restore(save.day);
        fire.Restore(save.nights, save.fuel, save.hasFireSaved);
        inventory.Restore(save.slots, save.tools);
        health.Restore(save.health);
        hunger.Load(save.hunger);
        player.transform.position = save.player;
        player.GetComponent<Rigidbody>().position = save.player;
        world.Saved = save.things;

        PieceData[] kinds = Resources.LoadAll<PieceData>("Pieces");
        foreach (RunSave.Piece piece in save.pieces)
        {
            Structure prefab = Array.Find(kinds, kind => kind.Kind == piece.kind).Prefab;
            Structure structure = Instantiate(prefab, BaseGrid.CenterOf(piece.cell), Quaternion.identity);
            structure.Restore(piece.cell, piece.health);
        }
        foreach (RunSave.Drop drop in save.drops)
        {
            ItemPickup.Put(new ItemStack(inventory.GetItem(drop.type), drop.count), drop.position, drop.isPulled ? player.transform : null);
        }
        foreach (RunSave.Drop drop in save.loot)
        {
            BossLoot.Put(drop.type, drop.position, inventory);
        }
    }
}
