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
public enum AbilityType { Passive, Basic, Skill, Spell, Ultimate, Additional, FollowUp, Counter }
public enum DamageType { Physical, Fire, Ice, Earth, Lightning, Light, Dark }
public class Context_Damage {
    public Unit Attacker;
    public IDamageable Target;
    public string Source;
    public DamageType Type;
    public float BaseDamage;
    public bool IsCrit;
    public bool IgnoreShield;
    public bool DEFPen;
    public float FinalDmg = 0f;
    public bool Additional = false;
    public int Depth;
}
public interface IHealable
{
    bool IsPlayer { get; }
    void ApplyHeal(float heal);
}
public interface IBuffHolder
{
    Char_Buff Buffs { get; }
}
public interface IBuffable
{
    bool IsPlayer { get; }
    void ApplyBuff(Buff_Inst inst);
}
public interface IControllable
{
    void ApplyControll();
}
public interface IMobilizable
{
    void ApplyMobilize();
}
// Container version
public interface IStatHolder
{
    Char_Stats Stats { get; }
}
public interface IAbilityContainer
{
    Char_Ability Ability { get; }
}
public interface IEffectReceiver
{
    void ApplyEffect(EffectContext ctx);
}
public class EffectContext { }
public interface IMoveable
{
    void Move(Vector2 dir);
}
public interface IKnockbackable
{
    void AddForce(Vector2 force);
}
//
public interface ICatalog {
    string ID { get; }
}