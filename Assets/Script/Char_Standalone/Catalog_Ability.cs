using System;
using System.Collections.Generic;
using UnityEngine;

public class AbilityCatalog {
    private static AbilityCatalog _instance;
    public static AbilityCatalog Instance => _instance ??= new AbilityCatalog();
    public AbilityCatalog() {
        Init();
    }
    private readonly Dictionary<string, Func<Unit, Ability>> _factories = new();
    private bool _isInitialized;
// asumsi object sudah di load
    public virtual void Init() {
        if (_isInitialized) return;
        _isInitialized = true;
        


        Register("Slash", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data {
                    Phases = new List<Ability_Phase> {
                        new Ability_Phase {
                          
                        }
                    }
                },
                Combo = new Ability_Combo {
                    MaxCombo = 3
                }
            };
            ab.OnCombatStart += (a) => {
                a.Data.Phases[0].Hitboxes = a.Owner.LoadedUnit.GetHitboxes("");
            };
            return ab;
        });
        Register("fireball", (owner) => {
            var ab = new Ability{ 
                Data = new Ability_Data { ID = "fireball"},
                Stock = new GameStock { Max = 1, RechargeTime = 3f }
            };
            ab.OnCombatStart += (self) => {
                foreach (var p in ab.Data.Phases) {
                    p.Hitboxes = owner.LoadedUnit.GetHitboxes("fireball");
                }
            };
            ab.OnRelease += (self) => {
                Debug.Log($"{self.Owner.Name} menembakkan Fireball ke arah {self.AIMDir}!");
            };
            return ab;
        });
        Register("dash", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data { Duration = 0.2f },
                Stock = new GameStock { Max = 1, RechargeTime = 5f }
            };

            ab.OnActiveUpdate += (self) => { };

            return ab;
        });
    }

    public void Register(string id, Func<Unit, Ability> factory) {
        _factories[id] = factory;
    }

    public Ability Create(string id, Unit owner) {
        if (_factories.TryGetValue(id, out var factory)) {
            return factory.Invoke(owner);
        }
        Debug.LogWarning($"[AbilityCatalog] Ability ID '{id}' belum terdaftar!");
        return null;
    }
}
