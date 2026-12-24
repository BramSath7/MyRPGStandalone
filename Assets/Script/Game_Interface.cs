using System;
using UnityEngine;
// sementara sebagian tanpa context agar bisa dipakai di standalone
public interface ITargetable {
    bool IsPlayer { get; }
    Vector2 Position { get; }
    bool IsValid { get; }
}
public interface IHitable: ITargetable {
    void OnHit(int dmg = 1);
}
// Object version 
public interface IDamageable: ITargetable {
    bool IsDead { get;  }
    float ApplyDamage(float damage);
    Context_Damage HandleDamage(Context_Damage ctx);
}
public interface IHealable: ITargetable {
    float ApplyHeal(float heal);
    Context_Heal HandleHeal(Context_Heal ctx);
}
public interface IForceable {
    Vector2 Position { get; }
    bool CanBeMoved { get; }
    void ApplyForce(ForceContext ctx);
    void CancelForce();
}

public class Context_Damage {
    public Unit Attacker;
    public IDamageable Target;
    //
    public ActionType ActionType;
    public HitForm HitForm;
    public DamageType DamageType;
    public ElementType Element;
    public string Source;
    //
    public float BaseDamage;
    public float ElementalMulti = 1f;
    public float BonusMulti = 1f;
    public float CritMulti = 1.5f;
    public float FinalMulti = 1f;
    // Flag
    public bool CritCheck;
    public bool IgnoreShield;
    public bool DEFPen;
    public bool TrueCheck;
    // Loop 
    public bool Additional = false;
    public int Depth;
    // 
    public float RawDamage => BaseDamage * ElementalMulti * BonusMulti * (CritCheck ? CritMulti : 1.5f) * FinalMulti;
    public float FinalDmg = 0f;
}
public class Context_Heal {
    public Unit Healer;
    public IHealable Target;
    public float BaseAmount;
    public float FinalAmount;
    public bool IsCrit;
    public bool AllowOverHeal;
}
public interface IBuffable {
    bool IsPlayer { get; }
    void ApplyBuff(Buff_Inst inst);
}
public class Context_Dash {
    public Unit Source;
    public Vector2 TargetPos;
    public float Duration = 0.15f;
    public AnimationCurve Curve;
    public bool UpdateFacing = true;
    public LayerMask StopMask;
}
[Serializable]
public class ForceContext {
    public Unit Source;
    public IForceable Target;
    public ForceType Type = ForceType.Dash;
    public Vector2 TargetPos;
    public float Duration = 0.15f;
    public AnimationCurve Curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public bool UpdateFacing = true;
    public LayerMask StopMask;
}
public class ContextWave {
    public Ability source;
    public IDamageable target;
    public Vector2 HitPosition;
    public Vector2 WaveOrigin;
    public bool IsAura;
}
//
public interface IPoolBucket {
    void ReleaseAll();
    void Clear();
}
//
public interface ICatalog {
    string ID { get; }
}