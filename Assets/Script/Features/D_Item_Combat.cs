using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Item/Combat")]
public class D_Item_Combat : Data_Item {
    public Item_Combat_Type CombatType = Item_Combat_Type.Ration;
    public Combat_Role Role = Combat_Role.Utility;
    [Header("Combat Usage")]
    public int MaxCombatCarry = 5;
    public float Cooldown = 10f;
    [Header("Inject Buff")]
    public float BuffDuration;
    public List<PointModifier> Mods;

    protected override void OnValidate() {
        base.OnValidate();
        Type = ItemType.Consumable;
    }
}
[System.Serializable]
public class Item_Combat : ItemCollection {
    public Item_Combat_Type CombatType;
    public Combat_Role Role;
    public ElementType Element;
    public Unit Owner { get; private set; }
    private GameObject prefab;
    //
    public int CurrentCombatCarry {  get; private set; }
    public int MaxCombatCarry { get; private set; }
    public float Cooldown { get; private set; }
    public bool IsEquippedInCombat { get; private set; }
    //
    public float BuffDuration { get; private set; }
    public List<PointModifier> Mods;
    private string AbilitySourceID => $"Combat_{CombatType}_{ID}";
    public Item_Combat(D_Item_Combat data) : base(data) {
        if (data != null) {
            CombatType = data.CombatType;
            Role = data.Role;
            MaxCombatCarry = data.MaxCombatCarry;
            Cooldown = data.Cooldown;
            BuffDuration = data.BuffDuration;
            Mods = data.Mods;
        }
    }
    public void Attach(Unit owner, int overrideCarry = -1) {
        if (Owner == owner) return;
        Detach();
        Owner = owner;
        CreateAbility(overrideCarry);
        Owner.Abilities.AddAbility("", AbilitySourceID);
    }
    public void Detach() {
        if (Owner == null) return;
        // Remove ability
        Owner.Abilities.RemoveAllAbilitiesFromSource(AbilitySourceID);
        Owner = null;
    }
    public void OnClick() => Use();
    //
    public bool Use(Ability ability = null) {
        if (Owner == null || Current <= 0) return false;

        int chargeLevel = ability?.Charge != null ? ability.Charge.CurrentLevel : 1;

        bool used = CombatType switch {
            Item_Combat_Type.Ration => UseRation(),
            Item_Combat_Type.Explosion => UseExplosion(ability),
            Item_Combat_Type.Injector => UseInjector(chargeLevel),
            Item_Combat_Type.Potion => UsePotion(),
            _ => false
        };
        if (used && Spend(1)) {
            if (ability != null && ability.Stock != null) {
                // Batasi Max Stock agar tidak melebihi sisa item di tas setelah recharge
                ability.Stock.Max = Mathf.Min(MaxCombatCarry, Current);
                CurrentCombatCarry = ability.Stock.Current;
            }
            return true;
        }
        return false;
    }
    //
    private bool UseRation() {
        var hp = Owner.Stats.Get<GamePoint>("Health");
        if (hp == null || hp.IsFull) return false;
        hp.Regen(5f);
        return true;
    }
    private bool UsePotion() {
        if (Mods == null || Mods.Count == 0) return false;
        foreach (var mod in Mods) {
            var point = Owner.Stats.Get<GamePoint>(mod.SourceID);
            if (point == null) continue;

            // Jika Percent == true, regen berdasarkan persentase Max point
            float healAmount = mod.Percent ? point.CurrentTotal * mod.Value : mod.Value;
            point.Regen(healAmount);
        }
        return true;
    }
    private bool UseExplosion(Ability ability) {
        if (prefab == null) return false;
        // Gunakan posisi Aim jika ada, fallback ke posisi Owner
        Vector3 spawnPos = ability.Aim.GetTargetPos(Owner.CurrentPos);
        Game_Pool.Instance.GetPool<Obj_Prop>(prefab).Get(spawnPos, Quaternion.identity);
        return true;
    }
    private bool UseInjector(int level) {
        if (Owner == null || Mods == null || Mods.Count == 0) return false;

        int chargeTier = Mathf.Max(1, level);
        string buffID = $"Buff_{AbilitySourceID}";
        var buff = new Buff_Inst(buffID, BuffDuration) {
            ID = buffID,
            Duration = BuffDuration,
        };
        buff.OnAdd += (b) => {
            foreach (var mod in Mods) {
                var m = new PointModifier(mod.SourceID, mod.Value * chargeTier, mod.Percent);
                b.Owner.Stats.AddMod("", m);
            }  
        };
        Owner.HandleBuff(buff);
        return true;
    }
    // Konversi menjadi Ability untuk slot tombol Combat
    public void CreateAbility(int overrideCarry = -1) {
        int carryLimit = overrideCarry > 0 ? overrideCarry : MaxCombatCarry;
        int initialStock = Mathf.Min(Current, carryLimit);

        AbilityCatalog.Instance.Register(AbilitySourceID, () => {
            var a = new Ability {
                Data = new Ability_Data {
                    ID = $"Combat_{CombatType}_{ID}",
                    Name = Name,
                    Desc = Data.Detail,
                    Element = Element,
                },
                Stock = new GameStock {
                    Max = carryLimit,
                    Current = initialStock,
                    RechargeTime = Cooldown
                }
            };
            BindingComponent(a);
            BindingEvents(a);
            return a;
        });
    }
    private void BindingComponent(Ability ability) {
        switch (CombatType) {
            case Item_Combat_Type.Potion:
                ability.Data.CastTime = 1.5f;
                break;
            case Item_Combat_Type.Explosion:
                ability.Aim = new Ability_Aim { 
                    MaxRange = 5f 
                };
                break;
            case Item_Combat_Type.Injector:
                ability.Data.CastTime = 2f;
                ability.Charge = new Ability_Charge {
                    MaxLevel = 3,
                    Enabled = true,
                    MaxTime = 2f
                };
                break;
        }
    }
    private void BindingEvents(Ability ability) {
        // Setelah Ability diaktifkan ke slot
        ability.OnAttach += (a) => {
            if (CombatType == Item_Combat_Type.Explosion) {
                prefab = GameCatalog.Instance.GetPrefab("Prop_Item");
            }
        };
        ability.OnDetach += (a) => {
            if (CombatType == Item_Combat_Type.Explosion) {
                prefab = null;
            }
        };
        // Setelah Gameobject dimuat
        ability.OnCombatStart += (a) => {
            if (a.Aim != null && a.BindObj != null) {
                a.Aim.Handle = a.BindObj.AIM;
            }
            IsEquippedInCombat = true;
        };
        ability.OnCombatEnd += (a) => {
            IsEquippedInCombat = false;
        };
        //
        ability.OnRelease += (a) => Use(a);
    }
}

public enum Item_Combat_Type {
    Ration, Potion, Gel, Injector,
    Explosion, Field, Relic,
}

public enum Combat_Role {
    Offensive,
    Defensive,
    Utility,
}
