using UnityEngine;

public class OffscreenIndicator2D : MonoBehaviour {
    [Header("Referensi")]
    public Transform Target;            // Objek tujuan 2D (NPC, Boss, Lokasi)
    public RectTransform IconRect;      // RectTransform dari UI Image ini
    [Header("Pengaturan Radius & Posisi")]
    public float MaxRadius = 250f;      // Jarak radius maksimal dari tengah layar (dalam piksel)
    public Vector2 TargetOffset = new Vector2(0, 1.5f); // Offset agar tepat di atas kepala target 2D
    public bool HideWhenOnScreen = false; // Centang jika ikon ingin hilang saat target terlihat di layar

    private Camera mainCam;

    private void Awake() {
        mainCam = Camera.main;
    }
    private void Start() {
        mainCam = Camera.main;
        if (IconRect == null) IconRect = GetComponent<RectTransform>();
    }

    private void Late(float dt) {
        if (Target == null || mainCam == null) {
            IconRect.gameObject.SetActive(false);
            return;
        }

        // 1. Ubah posisi 2D target di world ke koordinat piksel layar
        Vector2 targetWorldPos = (Vector2)Target.position + TargetOffset;
        Vector2 screenPos = mainCam.WorldToScreenPoint(targetWorldPos);
        // 2. Hitung vektor arah & jarak dari titik tengah layar ke posisi target
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 offsetFromCenter = screenPos - screenCenter;
        // 3. Cek apakah jarak target melebihi batas MaxRadius
        bool isOutsideRadius = offsetFromCenter.magnitude > MaxRadius;
        if (isOutsideRadius) {
            if (!IconRect.gameObject.activeSelf) IconRect.gameObject.SetActive(true);
            // Batasi jarak vektor agar menempel di tepi lingkaran MaxRadius
            Vector2 clampedOffset = Vector2.ClampMagnitude(offsetFromCenter, MaxRadius);
            IconRect.position = screenCenter + clampedOffset;
            // Putar panah/ikon menghadap ke arah target
            float angle = Mathf.Atan2(clampedOffset.y, clampedOffset.x) * Mathf.Rad2Deg;
            IconRect.rotation = Quaternion.Euler(0, 0, angle - 90f); // -90f jika gambar panah menghadap ke atas
        }
        else {
            // Jika target sudah berada di dalam lingkaran MaxRadius
            if (HideWhenOnScreen) {
                IconRect.gameObject.SetActive(false);
                return;
            }
            if (!IconRect.gameObject.activeSelf) IconRect.gameObject.SetActive(true);
            // Ikon menempel langsung di atas kepala target dengan rotasi tegak lurus
            IconRect.position = screenPos;
            IconRect.rotation = Quaternion.identity;
        }
    }
    public void SetTarget(Transform newTarget) {
        Target = newTarget;
        gameObject.SetActive(newTarget != null);
        if (Target != null) {
            NotifyTime.OnLate += Late;
        }
        else { NotifyTime.OnLate -= Late; }
    }
    public void OnDestroy() {
        NotifyTime.OnLate -= Late;
    }
}
