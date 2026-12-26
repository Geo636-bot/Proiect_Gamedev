using UnityEngine;

// wall made of wood or stone
public class WallPiece : Structure
{
    private const float Height = 2.2f; // collider height, nobody hits over it
    private const float Thickness = 0.45f;
    private const float Half = BaseGrid.CellSize * 0.5f;

    [SerializeField] private MeshFilter meshFilter;
    [SerializeField] private BoxCollider alongX;
    [SerializeField] private BoxCollider alongZ;

    protected override void ShowModel()
    {
        meshFilter.sharedMesh = StructureShapes.GetWall(IsStone, Sides, DamageState);
        FitColliders(alongX, alongZ, Sides);
    }

    // one box for each direction
    public static void FitColliders(BoxCollider alongX, BoxCollider alongZ, int sides)
    {
        float north = (sides & 1) != 0 ? Half : Thickness * 0.5f;
        float east = (sides & 2) != 0 ? Half : Thickness * 0.5f;
        float south = (sides & 4) != 0 ? Half : Thickness * 0.5f;
        float west = (sides & 8) != 0 ? Half : Thickness * 0.5f;
        alongX.center = new Vector3((east - west) * 0.5f, Height * 0.5f, 0f);
        alongX.size = new Vector3(east + west, Height, Thickness);
        alongZ.center = new Vector3(0f, Height * 0.5f, (north - south) * 0.5f);
        alongZ.size = new Vector3(Thickness, Height, north + south);
        alongZ.enabled = (sides & 5) != 0;
    }
}
