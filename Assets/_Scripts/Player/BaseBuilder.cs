using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// builds and takes back base pieces
[RequireComponent(typeof(PlayerInventory), typeof(PlayerModes))]
public class BaseBuilder : MonoBehaviour
{
    private const string PiecesPath = "Pieces"; // inside a Resources folder

    private enum Plan
    {
        Nothing,
        Build,
        TakeBack,
        Blocked
    }

    [SerializeField] private float darknessDistance = 2.5f; // no building this close to darkness
    [SerializeField] private float monsterDistance = 0.6f; // plus the monster size
    [SerializeField] private float gamepadDistance = 2f;
    [SerializeField] private float lineGap = 0.035f; // seconds between pieces

    public PieceData[] Pieces { get; private set; }
    public int Selected { get; private set; }
    public PieceData Piece => Pieces[Selected];
    public int LineCost { get; private set; }
    public ItemData LineMaterial { get; private set; }
    public bool IsDrawing { get; private set; }
    public bool HasEnough { get; private set; }

    public event Action SelectionChanged;
    public event Action<PieceData, int> Placed; // piece and number in the line
    public event Action TookBack;
    public event Action Refused;

    private PlayerInventory inventory;
    private PlayerModes modes;
    private Camera mainCamera;
    private CameraFollow cameraFollow;
    private BuildPreview preview;
    private readonly BuildLine line = new BuildLine();
    private readonly List<Vector2Int> cells = new List<Vector2Int>();
    private readonly List<Plan> plans = new List<Plan>();
    private readonly Dictionary<ItemData, int> refunds = new Dictionary<ItemData, int>();
    private readonly Dictionary<ItemData, int> stock = new Dictionary<ItemData, int>(); // items left after the plan
    private bool takesBack;
    private float nextWheelTime;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        modes = GetComponent<PlayerModes>();
        Pieces = Resources.LoadAll<PieceData>(PiecesPath);
        Array.Sort(Pieces, (a, b) => a.Order.CompareTo(b.Order));
        mainCamera = Camera.main;
        cameraFollow = mainCamera.GetComponent<CameraFollow>();
        preview = new GameObject("BuildPreview").AddComponent<BuildPreview>();
        modes.Changed += OnModeChanged;
        modes.NumberPressed += OnNumber;
        Monster.AttackStarted += OnAttackStarted;
    }

    void OnDestroy()
    {
        modes.Changed -= OnModeChanged;
        modes.NumberPressed -= OnNumber;
        Monster.AttackStarted -= OnAttackStarted;
    }

    private void OnModeChanged(PlayerMode mode)
    {
        bool isOpen = mode == PlayerMode.Build;
        cameraFollow.IsBuilding = isOpen;
        IsDrawing = false;
        if (!isOpen && preview != null)
        {
            preview.Hide();
        }
    }

    // close so the player can parry
    private void OnAttackStarted(Monster monster)
    {
        if (modes.Current == PlayerMode.Build)
        {
            modes.Close();
        }
    }

    private void OnNumber(int number)
    {
        if (modes.Current == PlayerMode.Build)
        {
            Select(number);
        }
    }

    public void Select(int number)
    {
        if (number >= 0 && number < Pieces.Length)
        {
            Selected = number;
            SelectionChanged?.Invoke();
        }
    }

    // after the camera has moved
    void LateUpdate()
    {
        if (modes.Current != PlayerMode.Build || Time.timeScale <= 0f)
        {
            return;
        }
        if (cameraFollow.IsAway)
        {
            modes.Close(); // camera is not on the player
            return;
        }

        ReadWheel();
        Vector2Int cell = BaseGrid.CellAt(AimPoint());
        ReadButtons(out bool build, out bool takeBack, out bool isHeld);
        if (!IsDrawing && (build || takeBack))
        {
            if (takeBack && BaseGrid.Current.Get(cell) == null)
            {
                modes.Close(); // right click on empty ground
                return;
            }
            IsDrawing = true;
            takesBack = takeBack;
            line.Start(cell);
        }
        if (IsDrawing)
        {
            line.Follow(cell);
            line.GetCells(cells);
            MakePlan();
            if (!isHeld)
            {
                IsDrawing = false;
                Carry();
                return;
            }
        }
        else
        {
            cells.Clear();
            cells.Add(cell);
            takesBack = false;
            MakePlan();
        }
        ShowPreview();
    }

    private void ReadWheel()
    {
        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        if (scroll != 0f && Time.unscaledTime >= nextWheelTime)
        {
            nextWheelTime = Time.unscaledTime + 0.1f;
            Select((Selected + (scroll > 0f ? Pieces.Length - 1 : 1)) % Pieces.Length);
        }
        if (Gamepad.current != null && Gamepad.current.dpad.right.wasPressedThisFrame)
        {
            Select((Selected + 1) % Pieces.Length);
        }
        if (Gamepad.current != null && Gamepad.current.dpad.left.wasPressedThisFrame)
        {
            Select((Selected + Pieces.Length - 1) % Pieces.Length);
        }
    }

    private void ReadButtons(out bool build, out bool takeBack, out bool isHeld)
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        build = (mouse != null && mouse.leftButton.wasPressedThisFrame && !overUI)
            || (pad != null && pad.rightTrigger.wasPressedThisFrame);
        takeBack = (mouse != null && mouse.rightButton.wasPressedThisFrame && !overUI)
            || (pad != null && pad.leftTrigger.wasPressedThisFrame);
        isHeld = takesBack && IsDrawing || takeBack
            ? (mouse != null && mouse.rightButton.isPressed) || (pad != null && pad.leftTrigger.isPressed)
            : (mouse != null && mouse.leftButton.isPressed) || (pad != null && pad.rightTrigger.isPressed);
    }

    private Vector3 AimPoint()
    {
        bool usesGamepad = Gamepad.current != null
            && (Mouse.current == null || Gamepad.current.lastUpdateTime > Mouse.current.lastUpdateTime);
        if (usesGamepad || Mouse.current == null)
        {
            return transform.position + transform.forward * gamepadDistance;
        }

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        return new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)
            ? ray.GetPoint(distance)
            : transform.position;
    }

    // decides what happens in every cell
    private void MakePlan()
    {
        plans.Clear();
        LineCost = 0;
        LineMaterial = Piece.Material;
        HasEnough = true;
        stock.Clear();
        // a gate is only one piece
        int first = !takesBack && Piece.Kind == PieceKind.Gate ? cells.Count - 1 : 0;
        for (int i = 0; i < cells.Count; i++)
        {
            Plan plan = i < first ? Plan.Nothing : takesBack ? PlanTakeBack(cells[i]) : PlanBuild(cells[i]);
            plans.Add(plan);
        }
    }

    private Plan PlanTakeBack(Vector2Int cell)
    {
        Structure structure = BaseGrid.Current.Get(cell);
        return structure == null ? Plan.Nothing : structure.CanChange ? Plan.TakeBack : Plan.Blocked;
    }

    private Plan PlanBuild(Vector2Int cell)
    {
        Structure old = BaseGrid.Current.Get(cell);
        if (old == null)
        {
            return IsFree(cell) ? PlanCost(Piece.Material, Piece.Price) : Plan.Blocked;
        }

        bool isBetter = CanReplace(old.Kind, Piece.Kind);
        if (!isBetter && old.DamageState == 0)
        {
            return Plan.Nothing;
        }
        if (!old.CanChange)
        {
            return Plan.Blocked;
        }
        // repaired with its own material
        return isBetter
            ? PlanCost(Piece.Material, Piece.Price)
            : PlanCost(old.Data.Material, old.Data.Price - old.Worth);
    }

    private Plan PlanCost(ItemData material, int price)
    {
        if (material == LineMaterial)
        {
            LineCost += price;
        }
        if (!stock.TryGetValue(material, out int left))
        {
            left = inventory.GetCount(material.Type);
        }
        if (left < price)
        {
            HasEnough = false;
            return Plan.Blocked;
        }
        stock[material] = left - price;
        return Plan.Build;
    }

    // stone replaces wood, gates replace walls
    private static bool CanReplace(PieceKind old, PieceKind piece)
    {
        return (old == PieceKind.Wood && piece == PieceKind.Stone)
            || (piece == PieceKind.Gate && (old == PieceKind.Wood || old == PieceKind.Stone));
    }

    private bool IsFree(Vector2Int cell)
    {
        BaseGrid grid = BaseGrid.Current;
        Vector3 center = BaseGrid.CenterOf(cell);
        if (!BaseGrid.Contains(cell) || grid.IsFire(cell) || grid.IsBlocked(cell)
            || Darkness.Current.DepthAt(center) > -darknessDistance || Darkness.Current.DepthAtNight(center) > -darknessDistance)
        {
            return false;
        }
        foreach (Monster monster in Monster.Alive)
        {
            Vector3 offset = monster.transform.position - center;
            offset.y = 0f;
            if (offset.magnitude < monsterDistance + monster.BodyRadius)
            {
                return false;
            }
        }
        return true;
    }

    private void Carry()
    {
        refunds.Clear();
        int number = 0;
        bool hasTaken = false;
        for (int i = 0; i < cells.Count; i++)
        {
            if (plans[i] == Plan.TakeBack)
            {
                TakeBack(BaseGrid.Current.Get(cells[i]));
                hasTaken = true;
            }
            else if (plans[i] == Plan.Build)
            {
                Build(cells[i], number++);
            }
        }
        foreach (KeyValuePair<ItemData, int> refund in refunds)
        {
            int left = inventory.Add(refund.Key.Type, refund.Value);
            if (left > 0)
            {
                ItemPickup.Spawn(new ItemStack(refund.Key, left), transform.position);
            }
        }
        if (hasTaken)
        {
            TookBack?.Invoke();
        }
        else if (number == 0 && plans.Contains(Plan.Blocked))
        {
            Refused?.Invoke();
        }
    }

    private void Build(Vector2Int cell, int number)
    {
        Structure old = BaseGrid.Current.Get(cell);
        if (old != null && !CanReplace(old.Kind, Piece.Kind))
        {
            inventory.Add(old.Data.Material.Type, -(old.Data.Price - old.Worth));
            old.Repair();
            Placed?.Invoke(old.Data, number);
            return;
        }

        bool isNew = old == null;
        if (!isNew)
        {
            TakeBack(old);
        }
        inventory.Add(Piece.Material.Type, -Piece.Price);
        Structure structure = Instantiate(Piece.Prefab, BaseGrid.CenterOf(cell), Quaternion.identity);
        structure.Place(cell, number * lineGap);
        if (isNew)
        {
            MovePlayerOut(structure);
        }
        Placed?.Invoke(Piece, number);
    }

    private void TakeBack(Structure structure)
    {
        ItemData material = structure.Data.Material;
        refunds.TryGetValue(material, out int amount);
        refunds[material] = amount + structure.Worth;
        structure.Remove();
    }

    // moves him out towards the fire
    private void MovePlayerOut(Structure structure)
    {
        Vector3 offset = transform.position - structure.transform.position;
        offset.y = 0f;
        if (!structure.Blocks || offset.magnitude > 1f)
        {
            return;
        }
        Vector3 inside = -structure.transform.position.normalized;
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.position = structure.transform.position + inside * 0.95f + Vector3.up * transform.position.y;
    }

    private void ShowPreview()
    {
        preview.Begin();
        for (int i = 0; i < cells.Count; i++)
        {
            bool isHover = !IsDrawing;
            if (plans[i] == Plan.Nothing && !isHover)
            {
                continue;
            }
            PreviewColor color = plans[i] == Plan.Build ? PreviewColor.Good
                : plans[i] == Plan.TakeBack ? PreviewColor.Back
                : plans[i] == Plan.Nothing ? PreviewColor.Neutral : PreviewColor.Bad;
            Structure old = BaseGrid.Current.Get(cells[i]);
            bool isRepair = old != null && !CanReplace(old.Kind, Piece.Kind);
            preview.Add(cells[i], takesBack ? null : isRepair ? old.Data : Piece, SidesOf(cells[i]), color);
        }
        preview.End();
    }

    // sides where the wall will connect
    private int SidesOf(Vector2Int cell)
    {
        int sides = 0;
        for (int side = 0; side < 4; side++)
        {
            Vector2Int next = cell + (side == 0 ? Vector2Int.up : side == 1 ? Vector2Int.right
                : side == 2 ? Vector2Int.down : Vector2Int.left);
            int index = cells.IndexOf(next);
            bool isPlanned = index >= 0 && plans[index] == Plan.Build && Piece.Kind != PieceKind.Spikes;
            if (isPlanned || BaseGrid.Current.IsSolid(next))
            {
                sides += 1 << side;
            }
        }
        return sides;
    }
}
