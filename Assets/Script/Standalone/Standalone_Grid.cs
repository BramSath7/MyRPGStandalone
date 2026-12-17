
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridBaseBuilder : MonoBehaviour
{
    [Header("Referensi Tilemap & Layer")]
    [SerializeField] private Tilemap _buildZoneTilemap;
    [SerializeField] private LayerMask _blockingLayers; // Layer bangunan, rintangan, dan pemain

    private readonly Dictionary<Vector3Int, GameObject> _placedFacilities = new Dictionary<Vector3Int, GameObject>();

    /// <summary>
    /// Memvalidasi apakah area grid berukuran size (1x1 hingga 2x2) kosong dan berada di zona aman.
    /// </summary>
    public bool CanBuildAt(Vector2 worldPos, Vector2Int size)
    {
        if (_buildZoneTilemap == null) return false;

        Vector3Int originCell = _buildZoneTilemap.WorldToCell(worldPos);

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector3Int checkCell = new Vector3Int(originCell.x + x, originCell.y + y, originCell.z);

                // 1. Pastikan sel berada di dalam BuildZone_Tilemap
                if (!_buildZoneTilemap.HasTile(checkCell))
                    return false;

                // 2. Pastikan belum ada fasilitas lain yang terdaftar di sel ini
                if (_placedFacilities.ContainsKey(checkCell))
                    return false;

                // 3. Cek tabrakan fisik 2D di tengah sel
                Vector2 cellCenter = _buildZoneTilemap.GetCellCenterWorld(checkCell);
                Collider2D overlap = Physics2D.OverlapBox(cellCenter, Vector2.one * 0.85f, 0f, _blockingLayers);
                if (overlap != null)
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Memunculkan (Instantiate) fasilitas markas jika validasi grid lolos.
    /// </summary>
    public bool TryPlaceFacility(GameObject facilityPrefab, Vector2 worldPos, Vector2Int size)
    {
        if (facilityPrefab == null || !CanBuildAt(worldPos, size))
            return false;

        Vector3Int originCell = _buildZoneTilemap.WorldToCell(worldPos);
        Vector3 spawnPos = _buildZoneTilemap.GetCellCenterWorld(originCell);

        // Geser titik tengah jika ukuran 2x2
        if (size.x > 1 || size.y > 1)
        {
            Vector3 cellSize = _buildZoneTilemap.cellSize;
            spawnPos += new Vector3((size.x - 1) * cellSize.x * 0.5f, (size.y - 1) * cellSize.y * 0.5f, 0f);
        }

        GameObject placedObj = Instantiate(facilityPrefab, spawnPos, Quaternion.identity);

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector3Int cell = new Vector3Int(originCell.x + x, originCell.y + y, originCell.z);
                _placedFacilities[cell] = placedObj;
            }
        }

        return true;
    }

    /// <summary>
    /// Membongkar fasilitas markas yang ada di posisi grid tertentu.
    /// </summary>
    public bool RemoveFacilityAt(Vector2 worldPos)
    {
        if (_buildZoneTilemap == null) return false;

        Vector3Int targetCell = _buildZoneTilemap.WorldToCell(worldPos);
        if (!_placedFacilities.TryGetValue(targetCell, out GameObject targetObj))
            return false;

        List<Vector3Int> keysToRemove = new List<Vector3Int>();
        foreach (var kvp in _placedFacilities)
        {
            if (kvp.Value == targetObj)
                keysToRemove.Add(kvp.Key);
        }

        foreach (var key in keysToRemove)
        {
            _placedFacilities.Remove(key);
        }

        if (targetObj != null)
            Destroy(targetObj);

        return true;
    }
}
