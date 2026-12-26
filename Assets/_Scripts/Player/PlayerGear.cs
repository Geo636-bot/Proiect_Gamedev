using System.Collections;
using UnityEngine;

// shows the tools and weapons
[RequireComponent(typeof(PlayerInventory))]
public class PlayerGear : MonoBehaviour
{
    // weakest first, prefabs have these names
    private static readonly ResourceType[] Weapons =
    {
        ResourceType.Spear, ResourceType.ClawSpear, ResourceType.IronSpear, ResourceType.Hammer
    };
    public const int HammerLevel = 4;

    [Header("Armor")]
    [SerializeField, Range(0f, 1f)] private float armorDamageFactor = 0.6f;

    [Header("Swing of the axe and the pickaxe")]
    [SerializeField] private Vector3 toolHandPosition = new Vector3(0.3f, 0.4f, 0.55f);
    [SerializeField] private float toolHandSize = 1.35f; // bigger during the swing
    [SerializeField] private float strikeTime = 0.1f; // seconds from top to target

    public Transform Weapon { get; private set; }
    public Transform Shield => shield.transform;
    public bool HasShield => Has(ResourceType.Shield);
    public bool HasAxe => Has(ResourceType.Axe);
    public bool HasPickaxe => Has(ResourceType.Pickaxe);
    public bool HasTorch => Has(ResourceType.Torch);
    public bool HasEmberHeart => Has(ResourceType.EmberHeart);
    public bool HasBoots => Has(ResourceType.Boots);
    public bool HasGuardian => Has(ResourceType.Guardian);
    public int Cores => inventory.GetCount(ResourceType.Core);
    public int Edges => inventory.GetCount(ResourceType.Edge); // times the weapon was sharpened
    public int WeaponLevel { get; private set; } // zero is bare hands

    private PlayerInventory inventory;
    private PlayerHealth health;
    private GameObject[] weaponModels;
    private GameObject axe;
    private GameObject pickaxe;
    private GameObject shield;
    private GameObject torch;
    private GameObject armor;
    private GameObject heart;
    private GameObject boots;
    private Coroutine swingRoutine;
    private Transform swungTool; // null when nothing is swung
    private Vector3 swungPosition; // where it hangs
    private Quaternion swungRotation;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<PlayerHealth>();
        weaponModels = System.Array.ConvertAll(Weapons, Create);
        axe = Create(ResourceType.Axe);
        pickaxe = Create(ResourceType.Pickaxe);
        shield = Create(ResourceType.Shield);
        torch = Create(ResourceType.Torch);
        armor = Create(ResourceType.Armor);
        heart = Create(ResourceType.EmberHeart);
        boots = Create(ResourceType.Boots);
        inventory.SlotsChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        inventory.SlotsChanged -= Refresh;
    }

    // zero is not a weapon
    public static int LevelOf(ResourceType type)
    {
        return System.Array.IndexOf(Weapons, type) + 1;
    }

    // right tool, null for bare hands
    public Transform ToolFor(ResourceType type)
    {
        if (type == ResourceType.Wood)
        {
            return HasAxe ? axe.transform : null;
        }
        bool isHard = type == ResourceType.Stone || type == ResourceType.Iron;
        return isHard && HasPickaxe ? pickaxe.transform : null;
    }

    // takes the tool off the back
    public void SwingToolFor(ResourceType type, float seconds)
    {
        StopSwing();
        Transform tool = ToolFor(type);
        if (tool != null)
        {
            swungTool = tool;
            swungPosition = tool.localPosition;
            swungRotation = tool.localRotation;
            ShowWeapon(false);
            swingRoutine = StartCoroutine(Swing(tool, seconds));
        }
    }

    public void StopSwing()
    {
        if (swingRoutine != null)
        {
            StopCoroutine(swingRoutine);
            PutBack();
        }
    }

    private void PutBack()
    {
        swungTool.localPosition = swungPosition;
        swungTool.localRotation = swungRotation;
        swungTool.localScale = Vector3.one;
        swungTool = null;
        swingRoutine = null;
        ShowWeapon(true);
    }

    // hides the weapon during a swing
    private void ShowWeapon(bool isShown)
    {
        if (Weapon != null)
        {
            Weapon.gameObject.SetActive(isShown);
        }
    }

    // must hit together with the chips
    private IEnumerator Swing(Transform tool, float seconds)
    {
        float hitTime = seconds * PlayerGatherer.HitMoment;
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            float up = Mathf.SmoothStep(0f, 1f, time / (hitTime - strikeTime));
            float down = Mathf.Clamp01((time - hitTime + strikeTime) / strikeTime);
            tool.localPosition = toolHandPosition;
            tool.localScale = Vector3.one * toolHandSize;
            tool.localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(10f, -75f, up), 85f, down * down), 0f, 0f) * Quaternion.Euler(0f, -90f, 0f);
            yield return null;
        }
        PutBack();
    }

    private bool Has(ResourceType type)
    {
        return inventory.GetCount(type) > 0;
    }

    private GameObject Create(ResourceType type)
    {
        Transform holder = TryGetComponent(out PlayerVisual visual) ? visual.Body : transform;
        return Instantiate(Resources.Load<GameObject>($"Player/{type}"), holder, false);
    }

    private void Refresh()
    {
        WeaponLevel = System.Array.FindLastIndex(Weapons, Has) + 1;
        for (int i = 0; i < weaponModels.Length; i++)
        {
            weaponModels[i].SetActive(i == WeaponLevel - 1 && swungTool == null);
        }
        Weapon = WeaponLevel > 0 ? weaponModels[WeaponLevel - 1].transform : null;

        axe.SetActive(HasAxe);
        pickaxe.SetActive(HasPickaxe);
        shield.SetActive(HasShield);
        torch.SetActive(HasTorch);
        bool hasArmor = Has(ResourceType.Armor);
        armor.SetActive(hasArmor);
        heart.SetActive(HasEmberHeart);
        boots.SetActive(HasBoots);
        health.DamageFactor = hasArmor ? armorDamageFactor : 1f;
    }
}
