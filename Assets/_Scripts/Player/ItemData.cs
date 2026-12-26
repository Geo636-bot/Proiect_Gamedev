using UnityEngine;

// the data of one item
[CreateAssetMenu(fileName = "NewItem", menuName = "Game/Item")]
public class ItemData : ScriptableObject
{
    [SerializeField] private ResourceType resourceType;
    [SerializeField] private string displayName = "Item";
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(1)] private int maxStack = 20;

    [Header("Food")]
    [SerializeField, Min(0f)] private float hungerRestore;
    [SerializeField, Min(0f)] private float healthRestore;

    public ResourceType Type => resourceType;
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxStack => maxStack;
    public float HungerRestore => hungerRestore;
    public float HealthRestore => healthRestore;
    public bool IsEdible => hungerRestore > 0f || healthRestore > 0f;
    // tools have their own HUD places
    public bool IsTool => maxStack == 1;
}
