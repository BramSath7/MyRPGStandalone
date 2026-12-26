using UnityEngine;
[System.Serializable]
public class ModStat : BuffConfig {
    public IDValue KeyMulti;
    public bool Percent;
    public override void Bind(Buff_Inst inst) {
        if (string.IsNullOrEmpty(KeyMulti.ID)) return;
        inst.OnAdd += (b) => b.Owner.Stats.AddMod(KeyMulti.ID, new PointModifier(b.ID, GetModuleValue(b), Percent));
        inst.OnRefresh += (b) => {
            b.Owner.Stats.RemoveMod(KeyMulti.ID, b.ID);
            b.Owner.Stats.AddMod(KeyMulti.ID, new PointModifier(b.ID, GetModuleValue(b), Percent));
        };
        inst.OnRemove += (b) => b.Owner.Stats.RemoveMod(KeyMulti.ID, b.ID);
    }
}
[System.Serializable]
public class ModShield : BuffConfig {
    public override void Bind(Buff_Inst inst) {
        inst.OnAdd += (b) => {
            if (!b.Owner.Stats.Has("Shield")) b.Owner.Stats.Add<GamePoint>("Shield");
            b.Owner.Stats.Get<GamePoint>("Shield")?.ModifyCurrent(GetModuleValue(b));
        };
        inst.OnRefresh += (b) => b.Owner.Stats.Get<GamePoint>("Shield")?.ModifyCurrent(GetModuleValue(b));
    }
}
[System.Serializable]
public class ModControll: BuffConfig {
    public ControllState ControllFlag = ControllState.None;
    public override void Bind(Buff_Inst inst) {
        inst.OnAdd += (b) => b.Owner.Status.AddCC(ControllFlag);
        inst.OnRemove += (b) => b.Owner.Status.RemoveCC(ControllFlag);
    }
}
[System.Serializable]
public class OvertimeDamage: BuffConfig {
    public DamageType Type = DamageType.DoT;
    public float TickMulti = 1f;
    public override void Bind(Buff_Inst inst) {
        inst.OnTrigger += (b) => {
            b.Source.CalcDmg(new Context_Damage {
                Attacker = b.Source,
                 Target = b.Owner.LoadedUnit,
                 ActionType = ActionType.Additional,
                 HitForm = HitForm.None,
                 DamageType = Type,
                 Element = b.Source.Element,
                 Source = b.ID,
                 BaseDamage = GetModuleValue(b),
                 Additional = true
            });
        };
    }
}