using System;
using UnityEngine;

[Serializable]
public class StatPointCost : Ability_Cost
{
    [Header("Stat Point (Stamina / Mana / Health)")]
    public string StatKey = "Stamina";
    public float FlatCost = 10f;
    [Range(0f, 1f)]
    public float MaxPercentCost = 0f;
    public bool KeepAtLeastOne = false;

    public override bool CanPay(Ability ability)
    {
        var point = ability?.Owner?.Stats?.Get<GamePoint>(StatKey);
        if (point == null) return false;

        float totalCost = GetTotalCost(point);
        return KeepAtLeastOne ? point.Current > totalCost : point.Current >= totalCost;
    }

    public override void Pay(Ability ability)
    {
        var point = ability?.Owner?.Stats?.Get<GamePoint>(StatKey);
        if (point == null) return;

        float totalCost = GetTotalCost(point);
        if (KeepAtLeastOne)
            totalCost = Mathf.Min(totalCost, Mathf.Max(0f, point.Current - 1f));

        if (totalCost > 0f)
            point.ModifyCurrent(-totalCost);
    }

    private float GetTotalCost(GamePoint point) => FlatCost + (point.CurrentTotal * MaxPercentCost);
}
// 2. Biaya Stock / Charge dari Ability itu sendiri
[Serializable]
public class Cost_Stack : Ability_Cost
{
    public bool Multiply = false;
    public int MinConsume = 1;
    public int MaxConsume = 5;

    // Opsional: bisa dibaca oleh EffectConfig setelah Pay() untuk scaling damage berdasarkan jumlah stock yang dikonsumsi
    [NonSerialized] public int LastConsumedAmount;

    public override bool CanPay(Ability ability)
    {
        if (ability?.Stock == null) return false;
        return ability.Stock.HasEnough(Mathf.Max(1, MinConsume));
    }

    public override void Pay(Ability ability)
    {
        LastConsumedAmount = 0;
        if (ability?.Stock == null) return;

        int min = Mathf.Max(1, MinConsume);
        int toConsume = min;

        if (Multiply)
        {
            int available = ability.Stock.Current;
            toConsume = Mathf.Clamp(available, min, Mathf.Max(min, MaxConsume));
        }

        if (ability.Stock.Consume(toConsume))
            LastConsumedAmount = toConsume;
    }
}

// 3. Biaya berbasis Referensi Langsung GamePoint (untuk suntikan dari Script / Weapon / Module)
[Serializable]
public class Cost_Special : Ability_Cost
{
    [NonSerialized] public GamePoint StatRef;
    public bool Percent = false;
    public float Amount = 0f;
    public bool KeepAtLeastOne = false;

    public Cost_Special() { }
    public Cost_Special(GamePoint statRef, float amount, bool percent = false, bool keepAtLeastOne = false)
    {
        StatRef = statRef;
        Amount = amount;
        Percent = percent;
        KeepAtLeastOne = keepAtLeastOne;
    }

    public override bool CanPay(Ability ability)
    {
        if (StatRef == null) return false;
        float finalCost = CalcCost();
        return KeepAtLeastOne ? StatRef.Current > finalCost : StatRef.Current >= finalCost;
    }

    public override void Pay(Ability ability)
    {
        if (StatRef == null) return;
        float finalCost = CalcCost();

        if (KeepAtLeastOne)
            finalCost = Mathf.Min(finalCost, Mathf.Max(0f, StatRef.Current - 1f));

        if (finalCost > 0f)
            StatRef.ModifyCurrent(-finalCost);
    }

    private float CalcCost()
    {
        if (StatRef == null) return 0f;
        return Percent ? StatRef.CurrentTotal * Amount : Amount;
    }
}
// 4. Biaya Stack / Charge dari Buff Aktif pada Unit (misal: menghabiskan Stack Sword Intent)
[Serializable]
public class Cost_BuffStack : Ability_Cost
{
    public string BuffID;
    public int RequiredAmount = 1;
    public bool ConsumeChargeInsteadOfStack = false;

    public override bool CanPay(Ability ability)
    {
        var buff = ability?.Owner?.Buff?.Get(BuffID);
        if (buff == null || buff.IsRemoved) return false;

        int req = Mathf.Max(1, RequiredAmount);
        return ConsumeChargeInsteadOfStack
            ? buff.Charge.HasEnough(req)
            : buff.Stack.Current >= req;
    }

    public override void Pay(Ability ability)
    {
        var buff = ability?.Owner?.Buff?.Get(BuffID);
        if (buff == null || buff.IsRemoved) return;

        int req = Mathf.Max(1, RequiredAmount);
        if (ConsumeChargeInsteadOfStack)
            buff.Charge.Consume(req);
        else
            buff.Stack.Remove(req);
    }
}
[Serializable]
public class Cost_Item : Ability_Cost
{
    [Tooltip("Kosongkan jika otomatis mengambil dari Ability.CustomRef (Item_Combat)")]
    public string ItemID;
    public int Amount = 1;

    public override bool CanPay(Ability ability)
    {
        if (ability == null || Amount <= 0) return true;

        // 1. Cek jika terikat dengan Item_Combat via CustomRef
        if (ability.CustomRef is Item_Combat combatItem)
        {
            return combatItem.Current >= Amount;
        }

        // 2. Cek langsung ke A_Inventory berdasarkan ItemID
        return !string.IsNullOrEmpty(ItemID)
            && A_Inventory.Instance != null
            && A_Inventory.Instance.Has(ItemID, Amount);
    }

    public override void Pay(Ability ability)
    {
        if (ability == null || Amount <= 0) return;

        if (ability.CustomRef is Item_Combat combatItem)
        {
            if (combatItem.Spend(Amount) && ability.Stock != null)
            {
                ability.Stock.Max = Mathf.Min(combatItem.MaxCombatCarry, combatItem.Current);
            }
            return;
        }

        if (!string.IsNullOrEmpty(ItemID))
        {
            A_Inventory.Instance?.Spend(ItemID, Amount);
        }
    }
}
