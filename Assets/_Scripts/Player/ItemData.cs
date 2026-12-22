using UnityEngine;

// one item as data (name, icon, stack size), so it can be changed from the Inspector
// the assets are in _Data/Resources/Items, one for each ResourceType
[CreateAssetMenu(fileName = "NewItem", menuName = "Game/Item")]
public class ItemData : ScriptableObject
{
    [SerializeField] private ResourceType resourceType;
    [SerializeField] private string displayName = "Item";
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(1)] private int maxStack = 20;

    public ResourceType Type => resourceType;
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxStack => maxStack;

    // PlayerHunger only knows how to eat berries for now
    public bool IsEdible => resourceType == ResourceType.Berries;
}
