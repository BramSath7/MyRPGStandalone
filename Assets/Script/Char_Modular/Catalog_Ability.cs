using System;
using System.Collections.Generic;
using UnityEngine;

public class AbilityCatalog {
    private static AbilityCatalog _instance;
    public static AbilityCatalog Instance => _instance ??= new AbilityCatalog();
    public AbilityCatalog() {
        Init();
    }
    private readonly Dictionary<string, Func<object, Ability>> _factories = new();
    private bool _isInitialized;
// asumsi object sudah di load
    public virtual void Init() {
        if (_isInitialized) return;
        _isInitialized = true;
        //Register("Slash", () => {
        //    var ab = new Ability {
        //        Data = new Ability_Data {
        //            Phases = new List<Ability_Phase> {
        //                new Ability_Phase { Icon = GameCatalog.Instance.GetAsset<Sprite>("Combo_1"), }
        //            },
        //        },
        //        Combo = new Ability_Combo { MaxCombo = 3 }
        //    };
        //    ab.OnAttach += (a) => {
        //        a.Data.Element = a.Owner.Element;
        //    };
        //    System.Action<Collider2D> hitboxListener = (other) => {
        //        if (other.TryGetEnemy(ab.Owner, out var enemy)) {
        //            var context = new Context_Damage {
        //                Attacker = ab.Owner,
        //                Target = enemy,
        //                BaseDamage = ab.Owner.Stats.Get("Attack").Value * 1.5f,
        //            };
        //            ab.Owner.CalcDmg(context);
        //        }
        //    };
        //    ab.OnCombatStart += (self) => {
        //        if (self.Owner?.LoadedUnit != null && self.Data.Phases.Count>0)
        //            self.Data.Phases[0].Hitboxes = self.Owner.LoadedUnit.GetHitboxes("");
        //        foreach (var phase in self.Data.Phases) {
        //            foreach (var hb in phase.Hitboxes) {
        //                hb.OnHit += hitboxListener;
        //            }
        //        }
        //    };
        //    ab.OnCombatEnd += (self) => {
        //        foreach (var phase in self.Data.Phases) {
        //            foreach (var hb in phase.Hitboxes) {
        //                hb.OnHit -= hitboxListener;
        //            }
        //        }
        //    };
        //    ab.OnRelease += (self) => {
        //        self.Owner.LoadedUnit.AnimBody(self.Owner.CurrentDir, "Slash");
        //    };
        //    return ab;
        //});
        //Register("fireball", () => {
        //    var ab = new Ability{ 
        //        Data = new Ability_Data { ID = "fireball"},
        //        Stock = new GameStock { Max = 1, RechargeTime = 3f }
        //    };
        //    ab.OnCombatStart += (self) => {
        //        foreach (var p in self.Data.Phases) {
        //            p.Hitboxes = self.Owner.LoadedUnit.GetHitboxes("fireball");
        //        }
        //    };
        //    ab.OnRelease += (self) => {
        //        self.Owner?.LoadedUnit.AnimBody(self.AIMDir,"Shoot");
        //        Debug.Log($"{self.Owner.Name} menembakkan Fireball ke arah {self.AIMDir}!");
        //    };
        //    return ab;
        //});
        //Register("dash", () => {
        //    var ab = new Ability {
        //        Data = new Ability_Data { Duration = 0.2f },
        //        Stock = new GameStock { Max = 1, RechargeTime = 5f }
        //    };

        //    ab.OnActiveUpdate += (self) => { };

        //    return ab;
        //});
    }
    public void Register(string id, Func<Ability> factory) {
        if (string.IsNullOrEmpty(id) || factory == null) return;
        _factories[id] = _ => factory();
    }
    public void Register(string id, Func<object, Ability> factory) {
        if (string.IsNullOrEmpty(id) || factory == null) return;
        _factories[id] = factory;
    }
    public void Unregister(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        _factories.Remove(id);
    }
    public void UnregisterAll(IEnumerable<string> ids)
    {
        if (ids == null) return;
        foreach (var id in ids)
        {
            if (!string.IsNullOrEmpty(id))
            {
                _factories.Remove(id);
            }
        }
    }
    public Ability Get(string id, object customRef = null) {
        if (string.IsNullOrEmpty(id)) return null;
        if (_factories.TryGetValue(id, out var factory)) {
            var ab = factory.Invoke(customRef);
            if (ab != null && customRef != null) ab.CustomRef = customRef;
            return ab;
        }

        Debug.LogWarning($"[AbilityCatalog] Ability ID '{id}' belum terdaftar!");
        return null;
    }
}
