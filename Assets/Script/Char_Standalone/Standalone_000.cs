using System.Collections.Generic;
using UnityEngine;
public class Sample_Unit : Unit {
    [Header("Extra Signature")]
    private Object_Pool<Ability_Proj> spellProjs;
    private Object_Pool<S_Obj_Mob> mobPools;
    private GameObject turretObj;
    private S_Obj_Armanent activeTurret;
    private S_Obj_Wave Wave;
    //
    public float RageThreshold = 0.5f;
    public float AttackPerStack = 3f;
    public GamePoint Syntesis;
    public Ability RageBasic;
    public Ability ElectricSpell;
    //
    private Buff_Inst Buff_Enhancer;
    private Buff_Inst Buff_ElectricShock;
    private Buff_Inst Buff_ElectricWorm;
    //
    private float currentSkillDamage = 0f;
    private bool hasHitTargetThisSwing = false;
    System.Action<Context_Damage> shockEffect = null;
    //
    public override void OnInstance(int level = 1) {
        Name = "000_LoserLord";
        LevelProgress.SetLevel(level);
        Syntesis = new GamePoint(10);
        var baseStat = new BaseStat { STR = 15, INT = 10, Agi = 9, Vit = 7 };
        Stats.InitBase(baseStat);
        Stats.Add(Syntesis, "Syntesis");
        // Signature Ability
        Abilities.Basic = new() {
            Data = new Ability_Data { ID = "slash", Name = "Slash"},
            Combo = new Ability_Combo {ComboWindow = -1f, MaxCombo = 3, },
            Stock = new GameStock { Max = 1, RechargeTime = 0.75f }
        };
        RageBasic = new Ability() {
            Data = new Ability_Data { ID = "rage_slash", Name = "Rage Slash", },
            Combo = new Ability_Combo { ComboWindow = 3f, MaxCombo = 3, }
        };
        Abilities.Skill = new() {
            Data = new Ability_Data { ID = "", Name = "", Desc = "" },
            Charge = new Ability_Charge { Enabled = true, MaxTime = 3f, MaxLevel = 3 },
            Stock = new GameStock { Max = 1, RechargeTime = 3f }
        };
        Abilities.Spell = new() {
            Data = new Ability_Data { ID = "stack_manipulate", Name = "Stack To Regen", },
            Costs = new List<Ability_Cost> { new Cost_Stack(){ minConsume = 5 } },
            Stock = new GameStock { Max = 30, RechargeTime = 3f },
        };
        ElectricSpell = new Ability() {
            Data = new Ability_Data { ID = "electric_spell", Name = "Electric Spell" },
            Stock = new GameStock { Max = 1, RechargeTime = 0.75f }
        };
        Abilities.Ultimate = new() {
            Data = new Ability_Data { ID = "electric_shock", Name = "Electric Shock", Duration = -1f },
            Costs = new List<Ability_Cost> { new Cost_Special { StatRef = Syntesis, amount = 5 } }
        };
        CreateSignature();
    }
    private void CreateSignature() {
        var Health = Stats.Get<GamePoint>("Health");
        var Attack = Stats.Get("Attack");
        #region 
        void updateAttackMod(int currentStack) {
            Stats.Get("Attack").SetMod(Buff_Enhancer.ID, currentStack * AttackPerStack);
        };
        void hpListener(float oldHp, float newHp){
            if (Health.Ratio <= RageThreshold) {
                if (Abilities.OverrideBasic != RageBasic) {
                    Abilities.SetSkill(overrideBasic: RageBasic, overrideSpell: Abilities.OverrideSpell);
                }
            }
            else if (Abilities.OverrideBasic == RageBasic) {
                Abilities.SetSkill(overrideBasic:null, overrideSkill:Abilities.OverrideSpell);
            }
        };
        void killListener(MobRuntime mob) => Buff_Enhancer.Stack.Add();
        void HitListener(Context_Damage ctx) {
            if (ctx.Attacker == this) {
                var bonusHit = new Context_Damage {
                    Attacker = this,
                    Target = ctx.Target,
                    Source = "BonusBuff",
                    Type = ctx.Type,
                    BaseDamage = ctx.FinalDmg * 0.25f,
                    Additional = true
                };
                this.CalcDmg(bonusHit);
            }
        };
        if (Buff_ElectricShock.IsActive) {
            shockEffect = ctx => {
                float bonusDmg = (Stats.Get("Attack").Value * 0.2f) + (Buff_Enhancer.Stack.Current * 0.1f);
                CalcDmg(new Context_Damage {
                    Target = ctx.Target,
                    Source = "BonusHit",
                    Type = DamageType.Dark,
                    BaseDamage = bonusDmg,
                    Additional = true
                });
            };
        }

        #endregion 
        #region Enhancer
        Buff_Enhancer = new(this, "Enhancer");
        Buff_Enhancer.Stack.Max = 50;
        Buff_Enhancer.OnAdd += e => {
            updateAttackMod(e.Stack.Current);
            Health.OnValue += hpListener;
            GameNotify.OnEnemyKilled += killListener;
            hpListener(Health.Current, Health.Current);
        };
        Buff_Enhancer.Stack.OnChanged += (oldStack, newStack) => updateAttackMod(newStack);
        Buff_Enhancer.OnRemove += e => {
            Stats.Get("Attack").RemoveModifier(e.ID);
            if (Abilities.OverrideBasic == RageBasic) {
                Abilities.SetSkill(overrideBasic: null, overrideSpell: Abilities.OverrideSpell);
            }
            Health.OnValue -= hpListener;
            GameNotify.OnEnemyKilled -= killListener;
        };
        #endregion
        #region Shock
        Buff_ElectricWorm = new(this, "ElectricWorm", interval: 1f);
        Buff_ElectricWorm.OnTrigger += e => { 
            if (IsAlive) {
                float healAmount = 5f * Syntesis.Current;
                Health.Regen(healAmount);
            }
        };
        Buff_ElectricShock = new(this, "ElectricShock", interval: 2f);
        Buff_ElectricShock.OnTrigger += e => {
            if (Abilities.Ultimate.TryPayCosts()) {
                ElectricShock();
            } else {
                e.SetActive(false);
            }
        };
        Buff_ElectricShock.OnEnable += e => {
            Buff_ElectricWorm.SetActive(false);
            Abilities.SetSkill(overrideBasic:Abilities.OverrideBasic, overrideSpell: ElectricSpell);
            ElectricShock();
            S_Helper_Calc.OnHit += HitListener;
        };
        Buff_ElectricShock.OnDisable += e => {
            if (Abilities.OverrideSpell == ElectricSpell) {
                Abilities.SetSkill(overrideBasic: Abilities.OverrideBasic, overrideSpell: null);
            }
            S_Helper_Calc.OnHit -= HitListener;
            Buff_ElectricWorm.SetActive(true);
            Abilities.Ultimate.Stock.Consume(); 
        };
        Buff_ElectricShock.SetActive(false);
        Buff_ElectricWorm.SetActive(true);
        #endregion
        Buff.Add(Buff_Enhancer);
        Buff.Add(Buff_ElectricShock);
        Buff.Add(Buff_ElectricWorm);
    }
    public override void OnCombatStart() {
        Abilities.Basic.OnRelease += BasicRelease;
        Abilities.Basic.SetupPhase(new List<Ability_Phase> {
            new Ability_Phase { Animation = "Basic",
                Icon = GameCatalog.Instance.GetAsset<Sprite>("Combo_1"),
                Hitboxes = LoadedUnit.abilityObjs[0].Combo[0].Hitboxes },
            new Ability_Phase { Animation = "Basic",
                Icon = GameCatalog.Instance.GetAsset<Sprite>("Combo_2"),
                Hitboxes = LoadedUnit.abilityObjs[0].Combo[1].Hitboxes }
        }, HandleBasicHitbox);
        //
        RageBasic.OnRelease += BasicRelease;
        RageBasic.SetupPhase(new List<Ability_Phase> { 
            new Ability_Phase { Animation = "Basic",
                Hitboxes = LoadedUnit.abilityObjs[0].Combo[0].Hitboxes }
        }, HandleBasicHitbox);
        //
        Abilities.Skill.Data.Phases = new List<Ability_Phase> {
            new Ability_Phase { Animation = "Skill",
                Hitboxes = LoadedUnit.abilityObjs[2].Combo[0].Hitboxes }
        };
        Abilities.Skill.OnRelease += SkillRelease;
        foreach (var hb in Abilities.Skill.Data.Phases[0].Hitboxes) {
            hb.OnHit += SkillHitbox;
        }
        //
        Abilities.Spell.AIMHandle = LoadedUnit.abilityObjs[3].AIM;
        Abilities.Spell.AIMHandle.Binding(this);
        Abilities.Spell.OnRelease += SpellRelease;

        ElectricSpell.AIMHandle = LoadedUnit.abilityObjs[3].AIM;
        ElectricSpell.AIMHandle.Binding(this);
        ElectricSpell.OnRelease += SpellRelease;
        //
        Wave = LoadedUnit.abilityObjs[4].Wave;
        Wave.OnWaveHit += UltimateHitbox;
        Abilities.Ultimate.OnRelease += UltimateRelease;
        //
        turretObj = GameCatalog.Instance.GetPrefab("Obj_Armanent");
        GameObject prefab = GameCatalog.Instance.GetPrefab("Obj_Proj");
        spellProjs = Game_Pool.Instance?.GetPool<Ability_Proj>(prefab);
        Buff_Enhancer.Stack.Remove();
    }
    public override void OnCombatEnd() {
        Abilities.Basic.OnRelease -= BasicRelease;
        RageBasic.OnRelease -= BasicRelease;
        Abilities.Skill.OnRelease -= SkillRelease;
        Abilities.Spell.OnRelease -= SpellRelease;
        ElectricSpell.OnRelease -= SpellRelease;
        Abilities.Ultimate.OnRelease -= UltimateRelease;

        if (Wave != null) Wave.OnWaveHit -= UltimateHitbox;
        foreach (var phase in Abilities.Basic.Data.Phases) {
            foreach (var hb in phase.Hitboxes) hb.OnHit -= HandleBasicHitbox;
        }
        foreach (var hb in Abilities.Skill.Data.Phases[0].Hitboxes) {
            hb.OnHit -= SkillHitbox;
        }
        Abilities.Ultimate.OnRelease -= UltimateRelease;
        if (activeTurret != null) {
            activeTurret.Despawn();
            activeTurret = null;
        }
        //
        Buff_Enhancer.Stack.ClearCurrent();

    }
    //
    private void BasicRelease(Ability ability) {
        int combo = ability.Combo.GetCombo();
        hasHitTargetThisSwing = false;
        LoadedUnit.AnimBody(CurrentDir, "Basic", combo);
        if (combo >= ability.Combo.MaxCombo - 1) {
            Buff_Enhancer.Stack.Add();
            ability.Combo.Reset();
        }
    }
    private void HandleBasicHitbox(Collider2D other) {
        if (Abilities.OverrideBasic == RageBasic) {
            RageBasicHitbox(other);
        } else { 
            BasicHitbox(other); 
        }
    }
    private void BasicHitbox(Collider2D other) {
        if (!other.TryGetEnemy(this, out var opponent)) return;
        var ctx = new Context_Damage() {
            Target = opponent, Source = "Basic", Type = DamageType.Lightning,
            BaseDamage = Stats.Get("Attack").Value
        };
        // pasti additional
        CalcDmg(ctx, shockEffect);
        if (!hasHitTargetThisSwing) {
            hasHitTargetThisSwing = true;
            Abilities.Basic.Combo.Advance();
        }
        Syntesis.Regen(1);
    }

    private void RageBasicHitbox(Collider2D other) {
        if (other.TryGetEnemy(this, out var opponent)) {
            opponent.ApplyDamage(Stats.Get("Attack").Value * 2f);
            if (!hasHitTargetThisSwing) {
                hasHitTargetThisSwing = true;
                RageBasic.Combo.Advance();
            }
            Syntesis.Regen(3);
        }
    }
    //
    private void SkillRelease(Ability ability) {
        int chargeLevel = Mathf.Max(1, ability.Charge.CurrentLevel);
        float chargeMulti = 1f + (chargeLevel * 0.4f);  // per level +0.4 / 40%
        int consumed = Abilities.CurrentBasic.Combo.Consume();
        float comboBonusMulti = consumed * 0.4f;        // +40% per combo
        currentSkillDamage = Stats.Get("Attack").Value * (chargeMulti + comboBonusMulti);
        if (consumed > 0) {
            Abilities.Spell.Stock.Add(consumed * 2);
        }
        LoadedUnit.AnimBody(CurrentDir, "Skill", chargeLevel -1);
    }
    private void SkillHitbox(Collider2D other) {
        if (other.TryGetEnemy(this, out var oponent)) {
            oponent.ApplyDamage(currentSkillDamage);
            Syntesis.Regen(1f);
            Buff_Enhancer.Stack.Add(1);
        }
    }
    //
    private void SpellRelease(Ability ability) {
        if (Buff_ElectricShock.IsActive) {
            if (activeTurret != null && !activeTurret.IsDead) {

            }
            return;
        }
        if (!activeTurret.IsAlive()) {
            activeTurret = turretObj.SummonTurret(this, ability.AIMHandle.LockedPos, 150f, 
                (t) => { if (activeTurret == t) activeTurret = null; },
                () => { Syntesis.Regen(1f); });
        }
        else { activeTurret.FireFromAIM(ability.AIMHandle, Stats.Get("Attack").Value * 1.5f); }
        if (ability.Stock.HasEnough(5)) {
            if (ability.TryPayCosts()) {
                spellProjs.SpawnFromAIM(CurrentPos, ability.AIMHandle, 5f, ProjHitbox);
            }
        }
    }
    private void ProjHitbox(Collider2D other) {
        if (other.TryGetComponent<IDamageable>(out var damageable)) {
            if (damageable.IsPlayer != this.IsPlayer) {
                damageable.ApplyDamage(Stats.Get("Attack").Value * 1.3f);
                Syntesis.Regen(1f);
            }
        }
    }
    //
    private void UltimateRelease(Ability ability) {
        if (Buff_ElectricShock.IsActive) {
            Buff_ElectricShock.SetActive(false);
            return;
        }
        if (ability.TryPayCosts()) {
            Buff_ElectricShock.SetActive(true);
        }
    }
    private void ElectricShock() {
        Wave.TriggerWave();
    }
    private void UltimateHitbox(Collider2D other) {
        if (other.TryGetEnemy(this, out var target)) {
            target.ApplyDamage(Stats.Get("Attack").Value * 3f);
        }
    }
}
