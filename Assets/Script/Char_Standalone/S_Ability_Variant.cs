using UnityEngine;

[System.Serializable]
public class Cost_Energy: Ability_Cost {
    public string stackId;
    public float reqStack = 0f;
    public override bool CanPay(Ability ability) {
        var energy = ability.Owner.Stats.Get<GamePoint>("Energy");
        return energy.HasValue(reqStack);
    }
    public override void Pay(Ability ability) {
        ability.Owner.Stats.Get<GamePoint>("Energy").ModifyCurrent(reqStack);
    }
}
[System.Serializable]
public class Cost_Stack: Ability_Cost {
    public bool multiply = false;
    public int minConsume = 1;
    public int maxConsume = 5;
    public override bool CanPay(Ability ability) {
        return ability.Stock.HasEnough(minConsume);
    }
    public override void Pay(Ability ability) {
        int toConsume = minConsume;
        if (multiply) {
            int available = ability.Stock.Current;
            toConsume = Mathf.Clamp(available, minConsume, maxConsume);
        }
        ability.Stock.Consume(toConsume);
    }
}
public class Cost_Special: Ability_Cost {
    public GamePoint StatRef;
    public bool Percent = false;
    public float amount = 0f;
    public override bool CanPay(Ability ability) {
        float finalCost = CalcCost();
        return StatRef.Current >= finalCost;
    }
    public override void Pay(Ability ability) {
        float finalCost = CalcCost();
        StatRef.ModifyCurrent(finalCost);
    }
    private float CalcCost() {
        if (Percent) {
            return StatRef.CurrentTotal * (amount);
        }
        return amount;
    }
}