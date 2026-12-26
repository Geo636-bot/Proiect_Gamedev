using UnityEngine;

public enum PieceKind
{
    Wood,
    Stone,
    Gate,
    Spikes
}

// one piece of the base
[CreateAssetMenu(fileName = "NewPiece", menuName = "Game/Base Piece")]
public class PieceData : ScriptableObject
{
    [SerializeField] private PieceKind kind;
    [SerializeField] private Sprite icon;
    [SerializeField] private ItemData material;
    [SerializeField, Min(1)] private int price = 1;
    [SerializeField, Min(1f)] private float health = 60f;
    [SerializeField] private Structure prefab;
    [SerializeField] private Mesh previewMesh; // walls make their own
    [SerializeField] private int order;

    public PieceKind Kind => kind;
    public Sprite Icon => icon;
    public ItemData Material => material;
    public int Price => price;
    public float Health => health;
    public Structure Prefab => prefab;
    public Mesh PreviewMesh => previewMesh;
    public int Order => order;
}
