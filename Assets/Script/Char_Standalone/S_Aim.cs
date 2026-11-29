using UnityEngine;
public class Ability_Aim: MonoBehaviour {
    public Unit Owner {  get; private set; }
    [Header("Visual")]
    public Transform Handle;
    public SpriteRenderer Highlight;
    public Transform Marker;
    //
    public Vector2 LockedPos => Handle != null ? (Vector2)Handle.position : Owner.CurrentPos;
    public Vector2 LockedDir => (LockedPos - Owner.CurrentPos).normalized;
    public ITargetable LockedTarget {  get; private set; }
    public float LockedDist => Vector2.Distance(Owner.CurrentPos, LockedPos);
    public bool IsVisible => Handle != null && Handle.gameObject.activeSelf;
    public bool LockTarget = true;
    public bool HasTarget => LockedTarget != null;
    [Header("Targeting")]
    public LayerMask targetMask;
    private void Awake() {
        Handle = transform.Find("Handle");
        SetVisible(false);
        if (Highlight != null) Highlight.enabled = false;
        if (Marker != null) Marker.gameObject.SetActive(false);
    }
    public void Binding(Unit newOwner) {
        Owner = newOwner;
        ResetAIM();
        SetVisible(false);
    }
    public void SetVisible(bool show) {
        if (Handle != null)
            Handle.gameObject.SetActive(show);
        if (!show)
            ClearHighlight();
    }
    //
    public void UpdateAIM(Vector2 delta, float range) {
        if (Owner == null) return;
        if (Handle ==null) return;
        if (delta.sqrMagnitude < 0.001f) return;
        Vector2 dir = delta.normalized;
        Handle.transform.position = Owner.CurrentPos + dir * range;
        UpdateTarget();
    }
    public void ResetAIM() {
        if (Owner == null) return;
        if (Handle == null) return;
        Handle.transform.position = Owner.CurrentPos;
        ClearHighlight();
    }
    //
    public void UpdateTarget() {
        if (!LockTarget) {
            LockedTarget = null;
            ClearHighlight();
            return;
        }
        var target = FindRaycastTarget();
        LockedTarget = target as ITargetable;
        if (target != null)
            HighlightTarget(target);
        else ClearHighlight();
    }
    public void HighlightTarget(IDamageable target) {
        if (Highlight == null) return;
        if (target is not Component c) {
            Highlight.enabled = false;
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
        LockedTarget = null;
        if (Highlight != null) Highlight.enabled = false;
        if (Marker != null) Marker.gameObject.SetActive(false);
    }
    //
    public IDamageable FindNearestTarget(float radius) {
        var hits = Physics2D.OverlapCircleAll(transform.position, radius, targetMask);
        IDamageable nearest = null;
        float nearestDist = float.MaxValue;
        foreach (var hit in hits) {
            if (!hit.TryGetComponent<IDamageable>(out var target)) continue;
            float dist = Vector2.Distance(transform.position, hit.transform.position);
            if (dist < nearestDist) {
                nearestDist = dist;
                nearest = target;
            }
        }
        return nearest;
    }
    public IDamageable FindRaycastTarget() {
        Vector2 dir = LockedDir;
        RaycastHit2D hit = Physics2D.Raycast(Owner.CurrentPos, dir, Vector2.Distance(Owner.CurrentPos, LockedPos), targetMask);
        if (hit.collider == null) return null;
        hit.collider.TryGetComponent(out IDamageable target);
        return target;
    }
    //
}


// rotate arrow 
// float angle = mathf.atan2(aim.lockeddir.y, aim.lockeddir.x) * mathfrad2deg 
// arrow.rotation = quaternion.euler(0,0, angle);

// line 
// vector2 start = aim.owner.currentpos;
// vector2 end = aim.lockedpos 
// vector2 dir = end - start 
// transform.pos = start + dir * 0.5f;
// transform.right = dir.normalized 
// vector3 scale = transform.localscale 
// scale.x = dir.magnitude;
// transform.localscale = scale;

