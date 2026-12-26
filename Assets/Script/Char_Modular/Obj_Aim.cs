using System.Collections.Generic;
using UnityEngine;

public class Obj_Aim : MonoBehaviour
{
    public Unit Owner { get; private set; }

    [Header("Config")]
    public Aim_Config Config = new();

    [Header("Visual")]
    public Transform AimVisual;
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
    public bool IsVisible => (Handle != null && Handle.gameObject.activeSelf) || (AimVisual != null && AimVisual.gameObject.activeSelf);
    public bool HasTarget => LockedTargets.Count > 0;

    public Vector2 TargetPos {
        get {
            if (LockTarget && LockedTarget is Component c)
                return c.transform.position;
            return LockedPos;
        }
    }

    private void Awake() {
        if (AimVisual == null) AimVisual = transform.Find("Visual");
        if (Handle == null) Handle = transform.Find("Handle");
        SetVisible(false);
    }

    public void Binding(Unit newOwner, Aim_Config overrideConfig = null) {
        Owner = newOwner;
        if (overrideConfig != null) Config = overrideConfig;
        ApplyShapeVisuals();
        ResetAIM();
        SetVisible(false);
    }
    public void ApplyShapeVisuals()
    {
        if (Config == null) return;

        Config.AIM?.ApplyShapeTransform(AimVisual);
        Config.Handle?.ApplyShapeTransform(Handle);
    }

    public void SetVisible(bool show) {
        bool showAim = show && Config != null && Config.AIM != null && Config.AIM.Shape != AreaShape.None;
        bool showHandle = show && Config != null && Config.Handle != null && Config.Handle.Shape != AreaShape.None;
        if (AimVisual != null) AimVisual.gameObject.SetActive(showAim);
        if (Handle != null) Handle.gameObject.SetActive(showHandle);

        if (!show) {
            ClearHighlight();
            return;
        }
        if (Owner == null) return; 
        if (AimVisual != null) {
            AimVisual.localPosition = Vector3.zero;
            if (Config.AIM.Shape == AreaShape.Cone)
                AimVisual.rotation = Owner.CurrentDir.GetRotationFromDir();
        }
        if (Handle != null) {
            Handle.localPosition = currentOffset;
        }
    }
    public void UpdateAIM(Vector2 normalizedDelta) {
        if (Owner == null || Config == null) return;

        if (AimVisual != null) AimVisual.localPosition = Vector3.zero;
        currentOffset = Config.AIM.ClampOffsetByShape(normalizedDelta, Owner.CurrentDir);

        if (Handle != null) {
            Handle.localPosition = currentOffset;
            if (Config.Handle.Shape == AreaShape.Box || Config.Handle.Shape == AreaShape.Cone)
                Handle.rotation = LockedDir.GetRotationFromDir();
        }

        if (AimVisual != null && Config.AIM.Shape == AreaShape.Cone) {
            AimVisual.rotation = LockedDir.GetRotationFromDir();
        }

        UpdateTarget();
    }

    public void ResetAIM() {
        currentOffset = Vector2.zero;
        if (AimVisual != null) AimVisual.localPosition = Vector3.zero;
        if (Handle != null) Handle.localPosition = Vector3.zero;
        ClearHighlight();
    }
    public void UpdateTarget() {
        LockedTargets.Clear();

        if (!LockTarget || Config == null) {
            ClearHighlight();
            return;
        }
        Config.Handle?.FindTargetsInShape(LockedPos, LockedDir, targetMask, MaxTargets, LockedTargets);
        if (LockedTargets.Count == 0 && Config.Handle != null && Config.Handle.Shape == AreaShape.Point && Owner != null)
            Owner.CurrentPos.FindTargetsAlongRay(LockedDir, LockedDist, targetMask, MaxTargets, LockedTargets);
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
}
