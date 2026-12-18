using UnityEngine;
// sementara sebagian tanpa context agar bisa dipakai di standalone
public interface ITargetable {
    bool IsPlayer { get; }
    Vector2 Position { get; }
    bool IsValid { get; }
}
public interface IHitable {
    void OnHit(int dmg = 1);
}
// Object version 
public interface IDamageable {
    bool IsPlayer { get; }
    bool IsDead { get;  }
    float ApplyDamage(float damage);
    Context_Damage HandleDamage(Context_Damage ctx);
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
public interface IHealable {
    bool IsPlayer { get; }
    void ApplyHeal(float heal);
}
public interface IBuffable {
    bool IsPlayer { get; }
    void ApplyBuff(Buff_Inst inst);
}
public interface IPoolBucket {
    void ReleaseAll();
    void Clear();
}
//
public interface ICatalog {
    string ID { get; }
}