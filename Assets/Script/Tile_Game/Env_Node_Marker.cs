using UnityEngine;

public class EnvironmentNodeMarker : MonoBehaviour {
    [Header("Konfigurasi Node")]
    public PhenomenonType phenomenonType = PhenomenonType.MineralVein;
    public string resourceID = "IronOre";
    public float yieldMultiplier = 1.0f;
    public int remainingAmount = -1; // -1 = infinite
    public Vector2Int areaSize = Vector2Int.one; // Bisa 1x1 atau 2x2 tile

    private void Start() => RegisterToGrid();

    public void RegisterToGrid() {
        if (Facility_System.Instance == null || Facility_System.Instance.grid == null) return;

        Vector3Int cellPos = Facility_System.Instance.grid.WorldToCell(transform.position);
        Vector2Int origin = new Vector2Int(cellPos.x, cellPos.y);

        // Buat 1 instance node yang dipakai bersama oleh area tile ini (misal node 2x2)
        EnvironmentNode sharedNode = new EnvironmentNode {
            Type = phenomenonType,
            ResourceID = resourceID,
            YieldMultiplier = yieldMultiplier,
            RemainingAmount = remainingAmount
        };

        for (int x = 0; x < areaSize.x; x++) {
            for (int y = 0; y < areaSize.y; y++) {
                Vector2Int targetPos = new Vector2Int(origin.x + x, origin.y + y);
                Facility_System.Instance.SetEnvironmentNodeAt(targetPos, sharedNode);
            }
        }
    }
}
