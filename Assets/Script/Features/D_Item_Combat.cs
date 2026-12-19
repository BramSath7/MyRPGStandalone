using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Item/Combat")]
public class D_Item_Combat : Data_Item {
    public Item_Combat_Type CombatType = Item_Combat_Type.Ration;
    public Combat_Role Role = Combat_Role.Utility;
    public ElementType Element;

    [Header("Ability Reference")]
    public C_A_Data AbilityData; // Langsung drag aset C_A_Data di Inspector

    [Header("Combat Usage")]
    public int MaxCombatCarry = 5;
    public float Cooldown = 10f; // Opsional jika ingin override Cooldown C_A_Data

    [Header("Effect Params (Dibaca oleh EffectConfig / NotifyItem)")]
    public float BuffDuration;
    public List<PointModifier> Mods;

    public override ItemCollection Create(int initial = 0)
    {
        return new Item_Combat(this, initial);
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        Type = ItemType.Consumable;
        MaxCombatCarry = Mathf.Max(1, MaxCombatCarry);
    }
}

[Serializable]
public class Item_Combat : ItemCollection {
    public Item_Combat_Type CombatType;
    public Combat_Role Role;
    public ElementType Element;
    public Unit Owner { get; private set; }

    public int CurrentCombatCarry { get; private set; }
    public int MaxCombatCarry { get; private set; }
    public float Cooldown { get; private set; }
    public bool IsEquippedInCombat { get; private set; }

    public float BuffDuration { get; private set; }
    public List<PointModifier> Mods;

    public D_Item_Combat CombatData => Data as D_Item_Combat;
    public string AbilityID => CombatData != null && CombatData.AbilityData != null
        ? CombatData.AbilityData.ID
        : $"Combat_{CombatType}_{ID}";

    public Item_Combat() { }
    public Item_Combat(D_Item_Combat data, int initial = 0) : base(data, initial) { }

    public override void Bind(Data_Item data) {
        base.Bind(data);
        if (data is D_Item_Combat cData)
        {
            CombatType = cData.CombatType;
            Role = cData.Role;
            Element = cData.Element;
            MaxCombatCarry = cData.MaxCombatCarry;
            Cooldown = cData.Cooldown;
            BuffDuration = cData.BuffDuration;
            Mods = cData.Mods != null ? new List<PointModifier>(cData.Mods) : new List<PointModifier>();
            CurrentCombatCarry = Mathf.Min(Current, MaxCombatCarry);
        }
    }

    public void Attach(Unit owner, int overrideCarry = -1)
    {
        if (Owner == owner) return;
        Detach();
        Owner = owner;

        // Pastikan C_A_Data sudah terdaftar di AbilityCatalog
        EnsureRegisteredInCatalog();

        // Tambahkan ability ke Unit (passing 'this' sebagai customRef jika sistemmu mendukung)
        var ability = Owner.Abilities.AddAbility(AbilityID, this);
        if (ability != null)
        {
            BindItemStockToAbility(ability, overrideCarry);
        }
    }

    public void Detach()
    {
        if (Owner == null) return;
        Owner.Abilities.RemoveAllAbilitiesFromSource(ID);
        Owner = null;
    }

    private void EnsureRegisteredInCatalog()
    {
        if (CombatData?.AbilityData == null) return;
        // Daftarkan factory C_A_Data ke catalog jika belum ada
        AbilityCatalog.Instance.Register(AbilityID, () => CombatData.AbilityData.Create());
    }

    private void BindItemStockToAbility(Ability ability, int overrideCarry = -1)
    {
        int carryLimit = overrideCarry > 0 ? overrideCarry : MaxCombatCarry;
        int initialStock = Mathf.Min(Current, carryLimit);
        CurrentCombatCarry = initialStock;

        // Sinkronisasi Stock Ability dengan jumlah item di tas
        if (ability.Stock != null)
        {
            ability.Stock.Max = carryLimit;
            ability.Stock.Current = initialStock;
            if (Cooldown > 0) ability.Stock.RechargeTime = Cooldown;
        }

        ability.OnCombatStart += (a) => IsEquippedInCombat = true;
        ability.OnCombatEnd += (a) => IsEquippedInCombat = false;

        // Setiap kali ability dilepas/dipakai, potong 1 stok dari tas
        ability.OnRelease += (a) =>
        {
            if (Spend(1) && a.Stock != null)
            {
                a.Stock.Max = Mathf.Min(MaxCombatCarry, Current);
                CurrentCombatCarry = a.Stock.Current;
            }
        };
    }
}
