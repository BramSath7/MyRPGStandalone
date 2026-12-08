using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Adventurer : Unit {
    public GameObject prefab;
    private Object_Pool<Ability_Proj> spellPool;
    public Adventurer() {
        Name = "LoserLord";
        Health = new GamePoint(500f);
        Energy = new GamePoint(100f);
        Attack = new GameStat(20f);
        //
        Abilities.Basic = new Ability { 
            Data = new Ability_Data {
                Name = "Combine",
                Cooldown = 0.2f
            }, 
            Combo = new Ability_Combo {
                MaxCombo = 3,
                ComboWindow = 2f
            },
        };
        Abilities.Skill = new Ability {
            Data = new Ability_Data {
                Name = "ChargeSlash",
                Cooldown = 5f,
            },
            Charge = new Ability_Charge {
                MaxLevel = 3,
                MaxTime = 3f,
            },
            Aim = new Ability_Aim
            {
                MaxRange = 10f
            }
        };
        Abilities.Spell = new Ability { 
            Data = new Ability_Data
            {

            },

        };
        Abilities.Ultimate = new Ability { };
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
        Abilities.Skill.AIMHandle = LoadedUnit.abilityObjs[1].AIM;
        Abilities.Skill.AIMHandle.Binding(this);
        //
        GameObject prefab = GameCatalog.Instance.GetPrefab("Obj_Proj");
        spellPool = Game_Pool.Instance?.GetPool<Ability_Proj>(prefab);

        Health.Refresh();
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
                LoadedUnit.HandleAnim(CurrentDir,"Basic");
                break;
        }
    }
    private void BasicRelease(Ability a) {
        a.Combo.Advance();
        Debug.Log($"Basic Cast {a.Combo.Current}");
    }
    private void OnBasic(Collider2D other) {
        if (!other.TryGetComponent<IDamageable>(out var target)) return;
        if (target.IsPlayer == IsPlayer) return;
        float damage = Attack.Value;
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
        proj.Init(a.AIMHandle.LockedPos, a.AIMHandle.LockedDir, 5);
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
// Instant Slash
// Coodown 
// OnRelease  
// OnActiveStart 

// Fire Ball 
// Cooldown     |   CastTime
// CastStart    |   CastEnd         |   Cooldown

// Charge Shot
// ChargeLimit  |   ChargeMax
// Charge       |   ChargeLevel
// Release 

// Combo 
// MaxCombo     |   ComboWindow
// ComboStart   |   ComboChanged    |   ComboEnd
// Release 

// Aura 
// Duration 
// ActiveStart  |   ActiveUpdate    |   ActiveEnd

// Dash 
// Cooldown 
// Release 
// ActiveStart  |   ActiveEnd

// Summon 
// OnRelease