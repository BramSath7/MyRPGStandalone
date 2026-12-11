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
        


        Register("Slash", () => {
            var ab = new Ability {
                Data = new Ability_Data {
                    Phases = new List<Ability_Phase> {
                        new Ability_Phase {
                          Icon = GameCatalog.Instance.GetAsset<Sprite>("Combo_1"),

                        }
                    }
                },
                Combo = new Ability_Combo { MaxCombo = 3 }
            };
            ab.OnCombatStart += (self) => {
                if (self.Owner?.LoadedUnit != null && self.Data.Phases.Count>0)
                    self.Data.Phases[0].Hitboxes = self.Owner.LoadedUnit.GetHitboxes("");
            };
            return ab;
        });
        Register("fireball", () => {
            var ab = new Ability{ 
                Data = new Ability_Data { ID = "fireball"},
                Stock = new GameStock { Max = 1, RechargeTime = 3f }
            };
            ab.OnCombatStart += (self) => {
                foreach (var p in ab.Data.Phases) {
                    p.Hitboxes = self.Owner.LoadedUnit.GetHitboxes("fireball");
                }
            };
            ab.OnRelease += (self) => {
                self.Owner?.LoadedUnit.AnimBody(self.AIMDir,"Shoot");
                Debug.Log($"{self.Owner.Name} menembakkan Fireball ke arah {self.AIMDir}!");
            };
            return ab;
        });
        Register("dash", () => {
            var ab = new Ability {
                Data = new Ability_Data { Duration = 0.2f },
                Stock = new GameStock { Max = 1, RechargeTime = 5f }
            };

            ab.OnActiveUpdate += (self) => { };

            return ab;
        });
    }
    public void Register(string id, Func<Ability> factory) {
        if (string.IsNullOrEmpty(id) || factory == null) return;
        _factories[id] = _ => factory();
    }
    public Ability Create(string id, object customRef = null) {
        if (string.IsNullOrEmpty(id)) return null;
        if (_factories.TryGetValue(id, out var factory)) {
            return factory.Invoke(customRef);
        }

        Debug.LogWarning($"[AbilityCatalog] Ability ID '{id}' belum terdaftar!");
        return null;
    }
}
