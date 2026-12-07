using System.Collections.Generic;
using UnityEngine;

public class Obj_Aim : MonoBehaviour {
    public Unit Owner { get; private set; }

    [Header("Visual")]
    public Transform Handle;
    public SpriteRenderer Highlight;
    public Transform Marker;

    [Header("Targeting")]
    public LayerMask targetMask;
    public bool LockTarget = true;
    [Tooltip("-1 untuk tanpa batas, >1 untuk multi target")] 
    public int MaxTargets = 1; 
    private Vector2 currentOffset;

    public Vector2 LockedPos => Handle != null ? (Vector2)Handle.position : (Owner != null ? Owner.CurrentPos : Vector2.zero);
    public Vector2 LockedDir {
        get {
            if (Owner == null) return Vector2.right;
            Vector2 diff = LockedPos - Owner.CurrentPos;
            return diff.sqrMagnitude > 0.0001f ? diff.normalized : Owner.CurrentDir;
        }
    }

    public ITargetable LockedTarget => LockedTargets.Count > 0 ? LockedTargets[0] : null;

    public List<ITargetable> LockedTargets { get; private set; } = new();

    public float LockedDist => Owner != null ? Vector2.Distance(Owner.CurrentPos, LockedPos) : 0f;
    public bool IsVisible => Handle != null && Handle.gameObject.activeSelf;
    public bool HasTarget => LockedTargets.Count > 0;

    // Posisi dunia: otomatis menempel ke LockedTarget jika LockTarget aktif, atau ke posisi Handle jika kosong
    public Vector2 TargetPos {
        get {
            if (LockTarget && LockedTarget is Component c) {
                return c.transform.position;
            }
            return LockedPos;
        }
    }

    private void Awake() {
        if (Handle == null) Handle = transform.Find("Handle");
        SetVisible(false);
    }

    public void Binding(Unit newOwner) {
        Owner = newOwner;
        ResetAIM();
        SetVisible(false);
    }

    public void SetVisible(bool show) {
        if (Handle != null)
            Handle.gameObject.SetActive(show);

        if (!show) {
            ClearHighlight();
        }
        else if (Owner != null && Handle != null) {
            Handle.position = Owner.CurrentPos + currentOffset;
        }
    }
    public void UpdateAIM(Vector2 normalizedDelta, float minRange, float maxRange, float targetingRadius = 1f) {
        if (Owner == null || Handle == null) return;

        float magnitude = Mathf.Clamp01(normalizedDelta.magnitude);
        if (magnitude < 0.001f) return;

        Vector2 dir = normalizedDelta.normalized;
        float distance = Mathf.Lerp(minRange, maxRange, magnitude);

        currentOffset = dir * distance;
        Handle.position = Owner.CurrentPos + currentOffset;

        UpdateTarget(targetingRadius);
    }

    public void ResetAIM() {
        currentOffset = Vector2.zero;
        if (Owner != null && Handle != null) {
            Handle.position = Owner.CurrentPos;
        }
        ClearHighlight();
    }

    public void UpdateTarget(float targetingRadius = 1f) {
        LockedTargets.Clear();

        if (!LockTarget) {
            ClearHighlight();
            return;
        }

        // 1. Cari target dalam radius titik Handle (diurutkan dari yang terdekat)
        FindTargetsInRadius(targetingRadius, LockedTargets);

        // 2. Jika di sekitar titik Handle tidak ada musuh, cek sepanjang garis Raycast dari Owner
        if (LockedTargets.Count == 0) {
            FindRaycastTargets(LockedTargets);
        }

        if (LockedTarget != null)
            HighlightTarget(LockedTarget);
        else
            ClearHighlight();
    }

    public void HighlightTarget(ITargetable target) {
        if (Highlight == null) return;
        if (target is not Component c) {
            ClearHighlight();
            return;
        }

        Highlight.enabled = true;
        Highlight.transform.position = c.transform.position;

        if (Marker != null) {
            Marker.gameObject.SetActive(true);
            Marker.position = c.transform.position;
        }
    }

    public void ClearHighlight() {
        LockedTargets.Clear();
        if (Highlight != null) Highlight.enabled = false;
        if (Marker != null) Marker.gameObject.SetActive(false);
    }
    public void FindTargetsInRadius(float radius, List<ITargetable> results) {
        results.Clear();
        var hits = Physics2D.OverlapCircleAll(LockedPos, radius, targetMask);
        if (hits.Length == 0) return;

        System.Array.Sort(hits, (a, b) => {
            float distA = ((Vector2)a.transform.position - LockedPos).sqrMagnitude;
            float distB = ((Vector2)b.transform.position - LockedPos).sqrMagnitude;
            return distA.CompareTo(distB);
        });

        foreach (var hit in hits) {
            if (MaxTargets > 0 && results.Count >= MaxTargets) break;
            if (!hit.TryGetComponent<ITargetable>(out var target)) continue;

            if (!results.Contains(target)) {
                results.Add(target);
            }
        }
    }
    public void FindRaycastTargets(List<ITargetable> results) {
        results.Clear();
        if (Owner == null) return;
        float dist = LockedDist;
        if (dist <= 0.01f) return;

        var hits = Physics2D.RaycastAll(Owner.CurrentPos, LockedDir, dist, targetMask);
        foreach (var hit in hits) {
            if (MaxTargets > 0 && results.Count >= MaxTargets) break;
            if (hit.collider == null || !hit.collider.TryGetComponent<ITargetable>(out var target)) continue;

            if (!results.Contains(target))
            {
                results.Add(target);
            }
        }
    }
}
