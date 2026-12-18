using System.Collections.Generic;
using UnityEngine;

public class Obj_Unit_World : Obj_Unit, ITargetable, IDamageable {
    public Rigidbody2D rb;
    public AudioSource walk;
    public AudioSource Ability;
    public Vector2 InputDir;

    public List<AbilityObj> abilityObjs;
    public Dictionary<string, AbilityObj> colliderMap = new();

    Vector2 ITargetable.Position => transform.position;
    bool ITargetable.IsValid => gameObject.activeSelf;
    bool IDamageable.IsPlayer => Runtime?.IsPlayer ?? false;
    bool IDamageable.IsDead => Runtime == null || !Runtime.IsAlive;
    public bool IsPlayer => Runtime?.IsPlayer ?? false;
    public bool IsDead => Runtime == null || !Runtime.IsAlive;

    protected override void Awake() {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();
        walk = GetComponent<AudioSource>();
        Ability = transform.Find("Ability")?.GetComponent<AudioSource>();
    }
    public override void BindObject(Unit u) {
        base.BindObject(u);
        colliderMap.Clear();
        if (abilityObjs == null) return;
        foreach (var col in abilityObjs)
            colliderMap[col.Group] = col;
    }
    public float ApplyDamage(float damage)
    {
        if (IsDead || damage <= 0f) return 0f;
        return Runtime.Stats.Get<GamePoint>("Health").Decay(damage);
    }
    public Context_Damage HandleDamage(Context_Damage applied)
    {
        if (IsDead || applied == null || applied.BaseDamage <= 0f)
            return applied;
        if (Runtime.Stats.Has("Invulnerablility"))
        {
            applied.FinalDmg = 0f;
            Runtime.ApplyBlocked(applied);
            return applied;
        }
        var blockStat = Runtime.Stats.Get<GamePoint>("Block");
        if (blockStat != null && blockStat.HasValue())
        {
            blockStat.ModifyCurrent(-1);
            applied.FinalDmg = 0f;
            Runtime.ApplyBlocked(applied);
            return applied;
        }
        float incomingDmg = applied.RawDamage;
        if (!applied.DEFPen)
        {
            var defStat = Runtime.Stats.Get("DEF");
            float defValue = defStat != null ? Mathf.Max(0f, defStat.Value) : 0f;
            float multiplier = 100f / (100f + defValue);
            incomingDmg = Mathf.Max(1f, incomingDmg * multiplier);
        }
        float absorb = 0f;
        if (!applied.IgnoreShield)
        {
            var shieldStat = Runtime.Stats.Get<GamePoint>("Shield");
            if (shieldStat != null && shieldStat.Current > 0f)
            {
                absorb = Mathf.Abs(shieldStat.ModifyCurrent(-incomingDmg));
                incomingDmg = Mathf.Max(0f, incomingDmg - absorb);
            }
        }
        if (incomingDmg > 0f)
        {
            float healthLost = Runtime.Stats.Get<GamePoint>("Health").ModifyCurrent(-incomingDmg);
            applied.FinalDmg = Mathf.Abs(healthLost);
        }
        else
        {
            applied.FinalDmg = 0f;
        }
        if (applied.FinalDmg > 0f || absorb > 0f)
        {
            applied.ApplyOnHit();
            if (IsDead)
            {
                applied.ApplyOnKill();
                Runtime.UnitDied();
            }
        }
        return applied;
    }


    // ... OnCombatStart, OnFixed, MoveTo, StartDash, HandleDamage, GetHitboxes tetap di sini
}
