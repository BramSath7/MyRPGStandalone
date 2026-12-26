using UnityEngine;
public static class G_Helper_Scene {
    // Asumsi default sprite menghadap ke Atas (0, 1). Ubah ke Vector2Int.right jika sprite default menghadap ke Kanan.
    public static Vector2Int GetOutputDirection(this int rotationZ)
    {
        int normalized = ((rotationZ % 360) + 360) % 360;
        switch (normalized)
        {
            case 0: return Vector2Int.up;    // Atas (0, 1)
            case 270: return Vector2Int.right; // Kanan (1, 0) -> hasil putar -90 derajat
            case 180: return Vector2Int.down;  // Bawah (0, -1) -> hasil putar -180 derajat
            case 90: return Vector2Int.left;  // Kiri (-1, 0) -> hasil putar -270 derajat
            default: return Vector2Int.up;
        }
    }
    public static Vector2 SnapTo4Dir(this Vector2 dir)
    {
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) {
            return dir.x > 0 ? Vector2.right : Vector2.left;
        }
        else {
            return dir.y > 0 ? Vector2.up : Vector2.down;
        }
    }
    public static RectInt CalculateBaseBounds(Vector2Int center, int level, int initialRadius, int radiusPerLevel)
    {
        int currentRadius = initialRadius + ((Mathf.Max(1, level) - 1) * radiusPerLevel);
        int size = (currentRadius * 2) + 1;
        return new RectInt(center.x - currentRadius, center.y - currentRadius, size, size);
    }
    public static Vector2Int GetRotatedSize(this FacilityTemplate template, int rotationZ)
    {
        if (template == null) return Vector2Int.one;
        bool isRotated = Mathf.Abs(rotationZ % 180) == 90;
        return isRotated ? new Vector2Int(template.size.y, template.size.x) : template.size;
    }
    public static Vector3 GetCenterWorldPos(this Grid grid, Vector3Int originCell, Vector2Int size)
    {
        Vector3 baseCenter = grid.GetCellCenterWorld(originCell);
        return baseCenter + new Vector3(
            (size.x - 1) * grid.cellSize.x * 0.5f,
            (size.y - 1) * grid.cellSize.y * 0.5f,
            0f
        );
    }
    public static Vector3Int ScreenToCell(this Grid grid, Vector2 screenPos) {
        float depth = -Camera.main.transform.position.z;
        Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        world.z = 0f;
        return grid.WorldToCell(world);
    }

    public static Vector2 GetRandomPositionInField(this Transform roam, Transform callback, Vector2 fieldSize)
    {
        Transform centerTransform = (roam != null) ? roam : callback;
        Vector2 center = centerTransform != null ? (Vector2)centerTransform.position : Vector2.zero;
        Vector2 half = fieldSize * 0.5f;

        return new Vector2(
            UnityEngine.Random.Range(center.x - half.x, center.x + half.x),
            UnityEngine.Random.Range(center.y - half.y, center.y + half.y)
        );
    }
    //
}
