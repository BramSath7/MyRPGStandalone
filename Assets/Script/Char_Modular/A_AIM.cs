
using UnityEngine;

[System.Serializable]
public class Ability_Aim
{
    [Header("Shape & Targeting")]
    public Aim_Config ShapeConfig = new();
    public bool LockTarget = true;

    [Header("Behaviour")]
    public bool Enabled => ShapeConfig != null && ShapeConfig.AIM != null && ShapeConfig.AIM.Shape != AreaShape.None;
    public bool AimOnly;
    public bool ResetOnRelease = true;

    [Header("Visibility")]
    public bool HideAimOnCast = false;
    public bool HideAimOnRelease = false;
    public bool HideAimOnEnd = true;

    [Header("Ref")]
    [System.NonSerialized] public Obj_Aim Handle;
    [System.NonSerialized] public Vector2 ScreenDelta;
    public event System.Action<Vector2> OnDrag;
    public Vector2 GetDirection(Vector2 fallbackDir) {
        if (Enabled && Handle != null && Handle.LockedDir.sqrMagnitude > 0.001f) {
            return Handle.LockedDir.normalized;
        }
        return fallbackDir.sqrMagnitude > 0.001f ? fallbackDir.normalized : Vector2.down;
    }

    public Vector2 GetTargetPos(Vector2 fallbackPos)
        => Enabled && Handle != null ? Handle.TargetPos : fallbackPos;

    public ITargetable GetLockedTarget()
        => Enabled && Handle != null ? Handle.LockedTarget : null;

    public void Bind(Obj_Aim objAim, Unit owner) {
        Handle = objAim;
        if (Handle != null) {
            Handle.Binding(owner, ShapeConfig);
            Handle.LockTarget = LockTarget;
        }
    }

    public void Begin()
    {
        if (!Enabled || Handle == null) return;
        if (ResetOnRelease)
        {
            ScreenDelta = Vector2.zero;
            Handle.ResetAIM();
        }
        Handle.LockTarget = LockTarget;
        Handle.SetVisible(true);
    }

    public void UpdateDrag(Vector2 delta, bool isHolding)
    {
        if (!Enabled || !isHolding) return;
        ScreenDelta = delta;
        Handle?.UpdateAIM(delta);
        OnDrag?.Invoke(delta);
    }

    public void End(bool forceReset = false)
    {
        if (ResetOnRelease || forceReset)
        {
            ScreenDelta = Vector2.zero;
            Handle?.ResetAIM();
            if (Handle != null) Handle.LockTarget = false;
        }
        if (Handle != null && HideAimOnEnd)
        {
            Handle.SetVisible(false);
        }
    }
    public void RefreshObjAim()
    {
        if (Handle == null) return;
        Handle.Config = ShapeConfig;
        Handle.LockTarget = LockTarget;
        Handle.ApplyShapeVisuals(); // Atau panggil ApplyShapeTransform pada AimVisual & Handle
    }
}