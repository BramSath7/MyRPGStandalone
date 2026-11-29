using UnityEngine;

public class Obj_Zone : MonoBehaviour {
    public string ID;
    public string Display;
    public bool disableAfterDiscover = true;
    private Collider2D zoneCollide;
    private bool isDiscovered = false;
    private void Awake() {
        zoneCollide = GetComponent<Collider2D>();
        zoneCollide.isTrigger = true;
    }
    private void Start() {
        if (Standalone_Manager.Instance.HasDiscoverZone(ID)) {
            Mark(true);
        }
    }
    private void OnTriggerEnter2D(Collider2D other) {
        if (isDiscovered) return;
        if (other.TryGetComponent<IDamageable>(out var dmg)) {
            Mark();
        }
    }
    public void Mark(bool silent = false) {
        isDiscovered = true;
        if (disableAfterDiscover && zoneCollide != null) {
            zoneCollide.enabled = false;
        }
        if (!silent) {
            GameNotify.DiscoverZone(ID);
            Standalone_Manager.Instance.AddDiscoverZone(ID);
        }
    }
}
