using UnityEngine;

public class TerrainPreviewHighlight : MonoBehaviour
{
    public static TerrainPreviewHighlight Instance { get; private set; }

    [SerializeField] private SpriteRenderer highlightRenderer;
    [SerializeField] private Color validColor = new Color(0.2f, 1f, 0.4f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    private void Awake()
    {
        Instance = this;
        Hide();
    }

    public void ShowAtCell(Vector3Int cellPos, bool isValid)
    {
        if (Facility_System.Instance == null || Facility_System.Instance.grid == null) return;

        gameObject.SetActive(true);
        Vector3 worldPos = Facility_System.Instance.grid.GetCenterWorldPos(cellPos, Vector2Int.one);
        worldPos.z = 0f;
        transform.position = worldPos;

        if (highlightRenderer != null)
            highlightRenderer.color = isValid ? validColor : invalidColor;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
