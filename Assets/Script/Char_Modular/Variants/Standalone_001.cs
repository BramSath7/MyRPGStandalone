using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Adventurer : Unit {
    public GameObject prefab;
    private Object_Pool<Ability_Proj> spellPool;
    public Adventurer() {
        Name = "LoserLord";
        Stats.InitBase(new BaseStat(15,9,6,8));
        Abilities.Basic = new Ability { 
            Data = new Ability_Data { Name = "Combine" }, 
            Combo = new Ability_Combo { MaxCombo = 3, ComboWindow = 2f },
            Stock = new GameStock { Max = 1, RechargeTime = 0.25f }
        };
        Abilities.Basic.Attach(this);
        Abilities.Basic.Stock.Initialize(1);
        //
        Abilities.Skill = new Ability {
            Data = new Ability_Data { Name = "ChargeSlash", },
            Charge = new Ability_Charge { MaxLevel = 3, MaxTime = 3f, },
            Aim = new Ability_Aim { MaxRange = 10f },
            Stock = new GameStock { Max = 1, RechargeTime = 5f }
        };
        Abilities.Skill.Attach(this);
        Abilities.Spell = new Ability { 
            Data = new Ability_Data { },
        };
        Abilities.Spell.Attach(this);
        Abilities.Ultimate = new Ability { };
        Abilities.Ultimate.Attach(this);
    }
    // After Object Loaded or in combat
    public override void OnCombatStart() {
        Abilities.Basic.OnBeginCast += BasicBegin;
        Abilities.Basic.OnRelease += BasicRelease;

        Abilities.Basic.Data.Phases = new List<Ability_Phase>() {
            new Ability_Phase {
                Animation = "Basic",
                Scale = 1f,
                Icon = GameCatalog.Instance.GetAsset<Sprite>("Combo_1"),
                Hitboxes = LoadedUnit.abilityObjs[0].Combo[0].Hitboxes
            },
            new Ability_Phase {
                Animation = "Basic",
                Scale = 1.2f,
                Icon = GameCatalog.Instance.GetAsset<Sprite>("Combo_2"),
                Hitboxes = LoadedUnit.abilityObjs[0].Combo[1].Hitboxes
            }
        };
        foreach (var phase in Abilities.Basic.Data.Phases) {
            foreach (var hb in phase.Hitboxes) {
                hb.OnHit += OnBasic;
            }
        }
        //
        Abilities.Skill.Data.Phases = new List<Ability_Phase>() {
            new Ability_Phase(){
                Animation = "",
                Scale = 1f
            }
        };
        Abilities.Skill.Charge.OnLevelChanged += SkillCharge;
        Abilities.Skill.OnRelease += SkillRelease;
        Abilities.Skill.Aim.Handle = LoadedUnit.abilityObjs[1].AIM;
        Abilities.Skill.Aim.Handle.Binding(this);
        //
        GameObject prefab = GameCatalog.Instance.GetPrefab("Obj_Proj");
        spellPool = Game_Pool.Instance?.GetPool<Ability_Proj>(prefab);
        Abilities.InitBaseAbilities();
        //
        base.OnCombatStart();
    }
    public override void OnCombatEnd() {
        Abilities.Basic.OnBeginCast -= BasicBegin;
        Abilities.Basic.OnRelease -= BasicRelease;
        foreach (var phase in Abilities.Basic.Data.Phases) {
            foreach (var hb in phase.Hitboxes) {
                hb.OnHit -= OnBasic;
            }
        }
        Abilities.Skill.Charge.OnLevelChanged -= SkillCharge;
        Abilities.Skill.OnRelease -= SkillRelease;
        base.OnCombatEnd();
    }
    //
    private void BasicBegin(Ability a) {
        int combo = a.Combo.GetCombo();
        switch (combo) {
            case 0:
                LoadedUnit.AnimBody(CurrentDir,"Basic");
                break;
        }
    }
    private void BasicRelease(Ability a) {
        a.Combo.Advance();
        a.Stock.Consume();
        Debug.Log($"Basic Cast {a.Combo.Current}");
    }
    private void OnBasic(Collider2D other) {
        if (!other.TryGetComponent<IDamageable>(out var target)) return;
        if (target.IsPlayer == IsPlayer) return;
        float damage = Stats.Get("Attack").Value;
        target.ApplyDamage(damage);
    }
    //
    private void SkillCharge(int a) {
        // Play Effect 

    }
    private void SkillRelease(Ability a) {
        // play anim
        Abilities.Basic.Combo.SetForced(2);
        float bonus = 1f + (a.Runtime.CurrentCharge * 0.5f);
        Debug.Log($"Released Lv {a.Runtime.CurrentCharge}");
    }
    //
    private void SpellRelease(Ability a) {
        // play anim

        // Linear Proj 
        var proj = spellPool.Get(CurrentPos, Quaternion.identity);
        proj.OnHit += SpellHit;
        proj.OnRelease = spellPool.Release;
        proj.Init(a.Aim.Handle.LockedPos, a.Aim.Handle.LockedDir, 5);
        // Orbit
        int projCount = 3;
        float angleStep = 360f / projCount;
        for (int i = 0; i < projCount; i++) {
            var orbit = spellPool.Get(CurrentPos, Quaternion.identity);
            orbit.OnHit += SpellHit;
            orbit.OnRelease = spellPool.Release;
            // lockedTarget (aim) / this.locked 
            // lockedPos (aim)
            orbit.InitOrbit((ITargetable)this.LoadedUnit, CurrentPos, 2.5f, 180f, i * angleStep, false, 0.5f);
        }
    }
    private void SpellHit(Collider2D other) {

    }
    private void SpellCasting(Ability a) {
        // facedir 
    }
    private void SpellActive(Ability a) {
        // facedir 
        // BeamEffect.spawn("", transform.pos)
        // BeamEffect.transform.pos = transform.pos
    }
    private void BeamEnd(Ability a) {
        // beameffect.destroy
    }
    //
    private void UltimateRelease()
    {
        // playanim
    }
    private void UltimateActive()
    {

    }
    private void UltimateEnd()
    {

    }
}
