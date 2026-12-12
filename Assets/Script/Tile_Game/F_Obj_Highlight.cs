using UnityEngine;
using UnityEngine.Tilemaps;

public class GridHighlightController : MonoBehaviour{
    [Header("Referensi Tilemap Overlay")]
    public Tilemap highlightTilemap;
    public TileBase validFootprintTile;   // Sprite kotak hijau transparan
    public TileBase invalidFootprintTile; // Sprite kotak merah transparan
    public TileBase radiusEffectTile;     // Sprite kotak biru/kuning transparan untuk radius efek

    public void ShowHighlight(Vector3Int originCell, Vector2Int size, int effectRadius, bool isValidPlacement)
    {
        highlightTilemap.ClearAllTiles();

        // 1. Gambar Radius Efek (jika fasilitas punya radius, misal radius > 0)
        if (effectRadius > 0 && radiusEffectTile != null)
        {
            Vector2Int centerOffset = new Vector2Int(originCell.x + size.x / 2, originCell.y + size.y / 2);
            for (int x = -effectRadius; x <= effectRadius; x++)
            {
                for (int y = -effectRadius; y <= effectRadius; y++)
                {
                    Vector3Int targetCell = new Vector3Int(centerOffset.x + x, centerOffset.y + y, 0);
                    highlightTilemap.SetTile(targetCell, radiusEffectTile);
                }
            }
        }

        // 2. Gambar Footprint Bangunan (menimpa warna radius di titik bangunan)
        TileBase footprintTile = isValidPlacement ? validFootprintTile : invalidFootprintTile;
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector3Int cellPos = new Vector3Int(originCell.x + x, originCell.y + y, 0);
                highlightTilemap.SetTile(cellPos, footprintTile);
            }
        }
    }

    public void ClearHighlight()
    {
        highlightTilemap.ClearAllTiles();
    }
}
