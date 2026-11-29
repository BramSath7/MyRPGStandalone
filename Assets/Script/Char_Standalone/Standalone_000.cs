using System.Collections.Generic;
using UnityEngine;
public class Sample_Unit : Unit {
    [Header("Extra Signature")]
    private Object_Pool<Ability_Proj> spellProjs;
    private GameObject turretObj;
    private S_Obj_Armanent activeTurret;
    private S_Obj_Wave Wave;
    public float RageThreshold = 0.5f;
    public float AttackPerStack = 3f;
    public GamePoint Syntesis;
    public Ability RageBasic;
    public Ability ElectricSpell;
    private Buff_Inst Buff_Enhancer;
    private Buff_Inst Buff_ElectricShock;
    private Buff_Inst Buff_ElectricWorm;
    //
    private float currentSkillDamage = 0f;
    private bool hasHitTargetThisSwing = false;
    public override void OnInstance(int level = 1) {
        Name = "LoserLord";
        LevelProgress = new Level() { CurrentLevel = level };
        Health = new GamePoint(500);
        Energy = new GamePoint(15);
        Attack = new GamePoint(35);
        Syntesis = new GamePoint(10);
        // Signature Ability
        Basic = new() {
            Data = new Ability_Data {
                ID = "slash",
                Name = "Slash",
                Cooldown = 0.75f,
            },
            Combo = new Ability_Combo {
                ComboWindow = -1f,
                MaxCombo = 3,
            }
        };
        RageBasic = new Ability() {
            Data = new Ability_Data {
                ID = "rage_slash",
                Name = "Rage Slash",
            },
            Combo = new Ability_Combo {
                ComboWindow = 3f,
                MaxCombo = 3,
            }
        };
        Skill = new() {
            Data = new Ability_Data {
                ID = "",
                Name = "",
                Desc = "",
                Cooldown = 3f
            },
            Charge = new Ability_Charge {
                Enabled = true,
                MaxTime = 3f, 
                MaxLevel = 3
            }
        };
        Spell = new() {
            Data = new Ability_Data {
                ID = "stack_manipulate",
                Name = "Stack To Regen",

            },
            Costs = new List<Ability_Cost> {
                new Cost_Stack(){
                    minConsume = 5
                }
            },
            Stock = new GameStock {
                Max = 30
            },
        };
        ElectricSpell = new Ability()
        {

        };
        Ultimate = new() {
            Data = new Ability_Data {
                ID = "electric_shock",
                Name = "Electric Shock",
                Cooldown = 2f,
                Duration = -1f
            },
            Costs = new List<Ability_Cost> {
                new Cost_Special {
                    StatRef = Syntesis,
                    amount = 5,
                }
            }
        };
        CreateSignature();
    }
    private void CreateSignature() {
        #region 
        void updateAttackMod(int currentStack) {
            Attack.RemoveModifier(Buff_Enhancer.ID);
            Attack.AddModifier(new PointModifier {
                SourceID = Buff_Enhancer.ID,
                Flat = currentStack * AttackPerStack
            });
        };
        System.Action<float, float> hpListener = (oldHp, newHp) => {
            if (Health.Ratio <= RageThreshold) {
                OverrideBasic = RageBasic;
            }
            else if (OverrideBasic == RageBasic) {
                OverrideBasic = null;
            }
        };
        System.Action<MobRuntime> killListener = mob => {
            Buff_Enhancer.Stack.Add();
        };
        System.Action<Context_Damage> OnHit = (ctx) => {
            if (ctx.Source != "Basic") return;
            float bonusDmg = (Attack.Value * 0.2f) + (Buff_Enhancer.Stack.Current * 0.1f);
            CalcDamage(ctx.Target, bonusDmg, DamageType.Dark, "", true);
        };
        #endregion 
        #region Enhancer
        Buff_Enhancer = new Buff_Inst {
            ID = "Enhancer",
            Owner = this,
        };
        Buff_Enhancer.Stack.Max = 50;
        Buff_Enhancer.OnAdd += e => {
            updateAttackMod(e.Stack.Current);
            Health.OnValue += hpListener;
            GameNotify.OnEnemyKilled += killListener;
            hpListener(Health.Current, Health.Current);
        };
        Buff_Enhancer.Stack.OnChanged += (oldStack, newStack) => updateAttackMod(newStack);
        Buff_Enhancer.OnRemove += e => {
            Attack.RemoveModifier(e.ID);
            if (OverrideBasic == RageBasic) {
                OverrideBasic = null;
            }
            Health.OnValue -= hpListener;
            GameNotify.OnEnemyKilled -= killListener;
        };
        #endregion
        #region Shock
        Buff_ElectricWorm = new Buff_Inst {
            ID = "ElectricWorm",
            Owner = this,
            Duration = -1f, 
            Interval = 1f
        };
        Buff_ElectricWorm.OnTrigger += e => { 
            if (IsAlive) {
                float healAmount = 5f * Syntesis.Current;
                Health.Regen(healAmount);
            }
        };
        Buff_ElectricShock = new Buff_Inst {
            ID = "ElectricShock",
            Owner = this,
            Duration = -1f,
            Interval = 2f
        };
        Buff_ElectricShock.OnTrigger += e => {
            if (Ultimate.TryPayCosts()) {
                ElectricShock();
            } else {
                e.SetActive(false);
            }
        };
        Buff_ElectricShock.OnEnable += e => {
            Buff_ElectricWorm.SetActive(false);
            //OverrideSpell = ElectricSpell;
            ElectricShock();
            this.OnHitCTX += OnHit;
        };
        Buff_ElectricShock.OnDisable += e => {
            //if (OverrideSpell == ElectricSpell) {
            //    OverrideSpell = null;
            //}
            this.OnHitCTX -= OnHit;
            Buff_ElectricWorm.SetActive(true);
            Ultimate.StartCooldown(); 
        };
        Buff_ElectricShock.SetActive(false);
        Buff_ElectricWorm.SetActive(true);
        #endregion
        Buff.Add(Buff_Enhancer);
        Buff.Add(Buff_ElectricShock);
        Buff.Add(Buff_ElectricWorm);
    }
    public override void OnCombatStart() {
        Basic.OnRelease += BasicRelease;
        Basic.Data.Phases = new List<Ability_Phase> {
            new Ability_Phase {
                Animation = "Basic",
                Icon = Resources.Load<Sprite>("Icons/Combo_1"),
                Hitboxes = LoadedUnit.abilityObjs[0].Hitboxes
            },
            new Ability_Phase {
                Animation = "Basic",
                Icon = Resources.Load<Sprite>("Icons/Combo_2"),
                Hitboxes = LoadedUnit.abilityObjs[1].Hitboxes
            }
        };
        //
        RageBasic.OnRelease += BasicRelease;
        RageBasic.Data.Phases = new List<Ability_Phase> {
            new Ability_Phase {
                Animation = "Basic",
                Hitboxes = LoadedUnit.abilityObjs[0].Hitboxes
            }
        };
        //
        Skill.Data.Phases = new List<Ability_Phase> {
            new Ability_Phase {
                Animation = "Skill",
                Hitboxes = LoadedUnit.abilityObjs[2].Hitboxes
            }
        };
        Skill.OnRelease += SkillRelease;
        //
        Spell.AIMHandle = LoadedUnit.abilityObjs[3].AIM;
        Spell.AIMHandle.Binding(this);
        Spell.OnRelease += SpellRelease;
        ElectricSpell.AIMHandle = LoadedUnit.abilityObjs[3].AIM;
        //
        Wave = LoadedUnit.abilityObjs[4].Wave;
        Wave.OnWaveHit += UltimateHitbox;
        Ultimate.OnRelease += UltimateRelease;
        //
        foreach (var phase in Basic.Data.Phases) {
            foreach (var hb in phase.Hitboxes) {
                hb.OnHit += HandleBasicHitbox;
            }
        }
        foreach (var hb in Skill.Data.Phases[0].Hitboxes) {
            hb.OnHit += SkillHitbox;
        }
        turretObj = GameCatalog.Instance.GetPrefab("Obj_Armanent");
        GameObject prefab = GameCatalog.Instance.GetPrefab("Obj_Proj");
        spellProjs = Game_Pool.Instance?.GetPool<Ability_Proj>(prefab);
        Buff_Enhancer.Stack.Remove();
    }
    public override void OnCombatEnd() {
        Basic.OnRelease -= BasicRelease;
        RageBasic.OnRelease -= BasicRelease;
        Skill.OnRelease -= SkillRelease;
        Spell.OnRelease -= SpellRelease;
        Wave.OnWaveHit -= UltimateHitbox;
        Ultimate.OnRelease -= UltimateRelease;
        //
        foreach (var phase in Basic.Data.Phases) {
            foreach (var hb in phase.Hitboxes) {
                hb.OnHit -= HandleBasicHitbox;
            }
        }
        foreach (var hb in Skill.Data.Phases[0].Hitboxes) {
            hb.OnHit += SkillHitbox;
        }
        if (activeTurret != null) {
            GameObject.Destroy(activeTurret.gameObject);
            activeTurret = null;
        }
        //
        Buff_Enhancer.Stack.Remove();
    }
    //
    private void BasicRelease(Ability ability) {
        int combo = ability.Combo.GetCombo();
        hasHitTargetThisSwing = false;
        LoadedUnit.HandleAnim(CurrentDir, "Basic", combo);
        if (combo >= ability.Combo.MaxCombo - 1) {
            Buff_Enhancer.Stack.Add();
            ability.Combo.Reset();
        }
    }
    private void HandleBasicHitbox(Collider2D other) {
        if (OverrideBasic == RageBasic) {
            RageBasicHitbox(other);
        } else { 
            BasicHitbox(other); 
        }
    }
    private void BasicHitbox(Collider2D other) {
        if (other.TryGetComponent<IDamageable>(out var target) && target.IsPlayer != this.IsPlayer) {
            CalcDamage(target, Attack.Value, DamageType.Lightning, "Basic");

            if (!hasHitTargetThisSwing) {
                hasHitTargetThisSwing = true;
                Basic.Combo.Advance();
            }
            Syntesis.Regen(1);
        }
    }
    private void RageBasicHitbox(Collider2D other) {
        if (other.TryGetComponent<IDamageable>(out var damageable)) {
            if (damageable.IsPlayer != this.IsPlayer) {
                damageable.ApplyDamage(Attack.Value * 2f);

                if (!hasHitTargetThisSwing) {
                    hasHitTargetThisSwing = true;
                    RageBasic.Combo.Advance();
                }
                Syntesis.Regen(3);
            }
        }
        if (other.TryGetComponent<IBuffable>(out var buffable)) {
            if (buffable.IsPlayer != this.IsPlayer) {
                var buff = new Buff_Inst() {

                };
                buffable.ApplyBuff(buff);
                Buff_Enhancer.Stack.Add();
            }
        }
    }
    //
    private void SkillRelease(Ability ability) {
        int chargeLevel = Mathf.Max(1, ability.Charge.CurrentLevel);
        float chargeMulti = 1f + (chargeLevel * 0.4f);  // per level +0.4 / 40%
        int consumed = Basic.Combo.Consume();
        float comboBonusMulti = consumed * 0.4f;        // +40% per combo
        currentSkillDamage = Attack.Value * (chargeMulti + comboBonusMulti);
        if (consumed > 0) {
            Spell.Stock.Add(consumed * 2);
        }
        LoadedUnit.HandleAnim(CurrentDir, "Skill", chargeLevel -1);
    }
    private void SkillHitbox(Collider2D other) {
        if (other.TryGetComponent<IDamageable>(out var target) && target.IsPlayer != this.IsPlayer) {
            target.ApplyDamage(currentSkillDamage);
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


        // summon turret pertamakali kalau di zona targeting belum ada turret
        if (activeTurret == null || activeTurret.IsDead) {
            GameObject obj = GameObject.Instantiate(turretObj, ability.AIMHandle.LockedPos, Quaternion.identity);
            activeTurret = obj.GetComponent<S_Obj_Armanent>();
            activeTurret.Init(this, 150f);
            activeTurret.OnAttackHit = () => { Syntesis.Regen(1f); };
            activeTurret.OnDestroyed = (turret) => {
                if (activeTurret == turret) activeTurret = null;
            };
        }
        else {
            activeTurret.Fire(
                ability.AIMHandle.LockedTarget,
                ability.AIMHandle.LockedPos,
                ability.AIMHandle.LockedDir, 
                Attack.Value * 1.5f);
        }
        if (ability.Stock.HasEnough(5)) {
            // juga ikutan menembak 
            var proj = spellProjs.Get(CurrentPos, Quaternion.identity);
            proj.OnHit += ProjHitbox;
            proj.OnRelease = spellProjs.Release;
            proj.Init(ability.AIMHandle.LockedPos, ability.AIMHandle.LockedDir, 5);
        }
    }
    private void ProjHitbox(Collider2D other) {
        if (other.TryGetComponent<IDamageable>(out var damageable)) {
            if (damageable.IsPlayer != this.IsPlayer) {
                damageable.ApplyDamage(Attack.Value * 1.3f);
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
        if (other.TryGetComponent<IDamageable>(out var target)) {
            if (target.IsPlayer != this.IsPlayer) {
                target.ApplyDamage(Attack.Value * 3f);
            }
        }
    }
}
