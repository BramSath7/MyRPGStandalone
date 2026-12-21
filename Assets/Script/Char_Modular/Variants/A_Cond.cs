using System;
using UnityEngine;
[Serializable]
public class Cast_Resource : Cast_Condition {
    public IDAmount Point;
    public override bool IsValid(Ability ability) {
        if (ability.Owner == null) return false;
        return ability.Owner.Stats.Get<GamePoint>(Point.ID).HasValue(Point.Value);
    }
}
[Serializable]
public class Cast_Buff : Cast_Condition {
    public IDValue Buff;
    public bool Invert; // Centang jika syaratnya "TIDAK boleh punya buff ini"

    public override bool IsValid(Ability ability) {
        if (ability.Owner == null) return false;
        bool hasBuff = ability.Owner.Buff.HasActiveStack(Buff.ID, Buff.Value);
        return Invert ? !hasBuff : hasBuff;
    }
}
[Serializable]
public class Cast_Threshold : Cast_Condition {
    public IDAmount Threshold;
    public bool MustBeBelow = true;
    public override bool IsValid(Ability ability) {
        if (ability.Owner == null) return false;
        bool hpRatio = ability.Owner.Stats.Get<GamePoint>("Health").HasPercent(Threshold.Value);
        return MustBeBelow ? !hpRatio : hpRatio;
    }
}
[Serializable]
public class Cast_Controll : Cast_Condition {
    public override bool IsValid(Ability ability) {
        if (ability.Owner == null) return false;
        return !ability.Owner.Status.CanAct();
    }
}