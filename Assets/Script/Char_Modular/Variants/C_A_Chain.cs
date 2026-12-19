using System.Collections.Generic;
using UnityEngine;

public class MrChain : AbilityCatalog {
    private static MrChain _instance;
    public static new MrChain Instance => _instance ??= new MrChain();

    public override void Init() {
        base.Init();

        // =================================================================
        // 1. BASE ABILITIES (ROOT)
        // =================================================================
        Register("combo_hand", () => CreateMeleeChainAbility(
            id: "combo_hand",
            name: "Hand Combo",
            hitboxKey: "combo_hand",
            dmgMult: 0.8f,
            stockMax: 1,
            recharge: 2f,
            triggerType: ActionPhase.OnMeleeHit
        ));

        Register("combo_leg", () => CreateMeleeChainAbility(
            id: "combo_leg",
            name: "Leg Combo",
            hitboxKey: "combo_leg",
            dmgMult: 0.9f,
            stockMax: 1,
            recharge: 2f,
            triggerType: ActionPhase.OnMeleeHit
        ));

        Register("elemental", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "elemental", Name = "Elemental Shift" },
                Stock = new GameStock { Max = 1, RechargeTime = 4f }
            };
            ab.OnRelease += (self) => {
                self.Stock.Consume();
                // Logika rotasi elemen bisa dipasang di Unit atau di sini
            };
            return ab;
        });

        Register("qi", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "qi", Name = "Qi Channeling" },
                Charge = new Ability_Charge { Enabled = true, MaxTime = 3f, MaxLevel = 3 },
                Stock = new GameStock { Max = 1, RechargeTime = 5f }
            };
            ab.OnRelease += (self) => self.Stock.Consume();
            return ab;
        });

        // =================================================================
        // 2. HAND BRANCH (Basic > Skill / Spell / Ultimate)
        // =================================================================
        Register("hand_strike", () => CreateMeleeChainAbility(
            id: "hand_strike",
            name: "Hand Strike",
            hitboxKey: "hand_strike",
            dmgMult: 1.2f,
            triggerType: ActionPhase.OnMeleeHit
        ));

        Register("hand_aura", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "hand_aura", Name = "Hand Aura" }
            };
            ab.OnRelease += (self) => {
                // Memicu transisi ke HAND_TIER2 (membuka AuraBlast)
                if (self.Owner is ChainLord lord)
                {
                    lord.Chain?.TriggerSignal("hand_aura", ActionPhase.OnRelease);
                }
            };
            return ab;
        });

        Register("hand_blast", () => CreateMeleeChainAbility(
            id: "hand_blast",
            name: "Hand Blast",
            hitboxKey: "hand_blast",
            dmgMult: 1.6f,
            triggerType: ActionPhase.OnRelease
        ));

        // =================================================================
        // 3. LEG BRANCH (Skill > Basic / Skill / Ultimate)
        // =================================================================
        Register("leg_strike", () => CreateMeleeChainAbility(
            id: "leg_strike",
            name: "Leg Strike",
            hitboxKey: "leg_strike",
            dmgMult: 1.25f,
            triggerType: ActionPhase.OnRelease
        ));

        Register("step", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "step", Name = "Phantom Step", Duration = 0.2f }
            };
            ab.OnRelease += (self) => {
                // Memicu transisi ke LEG_TIER2 (membuka StepStrike)
                if (self.Owner is ChainLord lord) {
                    lord.Chain?.TriggerSignal("step", ActionPhase.OnRelease);
                }
            };
            return ab;
        });

        Register("leg_blast", () => CreateMeleeChainAbility(
            id: "leg_blast",
            name: "Leg Blast",
            hitboxKey: "leg_blast",
            dmgMult: 1.6f,
            triggerType: ActionPhase.OnRelease
        ));

        // =================================================================
        // 4. TIER 3 FINISHERS (Basic > Spell > Ultimate & Skill > Skill > Basic)
        // =================================================================
        Register("aura_blast", () => CreateMeleeChainAbility(
            id: "aura_blast",
            name: "Aura Blast",
            hitboxKey: "aura_blast",
            dmgMult: 2.5f,
            triggerType: ActionPhase.OnRelease
        ));

        Register("step_strike", () => CreateMeleeChainAbility(
            id: "step_strike",
            name: "Step Strike",
            hitboxKey: "step_strike",
            dmgMult: 2.3f,
            triggerType: ActionPhase.OnRelease
        ));
    }

    // Helper internal agar tidak mengulang setup Hitbox, Damage, dan Chain Trigger di setiap jurus
    private Ability CreateMeleeChainAbility(string id,string name, string hitboxKey, float dmgMult, ActionPhase triggerType, int stockMax = 1, float recharge = 0f) {
        var ab = new Ability {
            Data = new Ability_Data {
                ID = id,
                Name = name,
                Phases = new List<Ability_Phase> { new Ability_Phase() }
            },
            Stock = new GameStock { Max = stockMax, RechargeTime = recharge }
        };

        // Simpan handler dalam variabel lokal agar bisa di-unsubscribe dengan bersih saat OnDetach
        System.Action<Collider2D> hitHandler = (col) => {
            if (ab.Owner == null) return;

            if (col.TryGetEnemy(ab.Owner, out var target)) {
                float atk = ab.Owner.Stats.Get("Attack")?.Value ?? 0f;
                int lvl = ab.level != null ? Mathf.Max(1, ab.level.CurrentLevel) : 1;

                ab.Owner.CalcDmg(new Context_Damage {
                    Attacker = ab.Owner,
                    Target = target,
                    //Element = ab.Data.Element, // Otomatis memakai elemen aktif dari Sync()
                    BaseDamage = atk * (dmgMult * lvl)
                });

                if (triggerType == ActionPhase.OnMeleeHit && ab.Owner is ChainLord lord) {
                    lord.Chain?.TriggerSignal(id, ActionPhase.OnMeleeHit);
                }
            }
        };

        // 1. Pasang Hitbox & subscribe OnHit saat Attach
        ab.OnAttach += (self) => {
            if (self.Owner?.LoadedUnit == null || self.Data.Phases.Count == 0) return;

            var hitboxes = self.Owner.LoadedUnit.GetHitboxes(hitboxKey);
            self.Data.Phases[0].Hitboxes = hitboxes;

            if (hitboxes != null)
            {
                for (int i = 0; i < hitboxes.Count; i++)
                {
                    hitboxes[i].OnHit += hitHandler;
                }
            }
        };

        // 2. Wajib unsubscribe OnHit saat Detach agar damage tidak dobel saat dipasang lagi nanti
        ab.OnDetach += (self) => {
            if (self.Data.Phases.Count == 0) return;
            var hitboxes = self.Data.Phases[0].Hitboxes;

            if (hitboxes != null) {
                for (int i = 0; i < hitboxes.Count; i++)  {
                    hitboxes[i].OnHit -= hitHandler;
                }
            }
        };

        // 3. Jika trigger bertipe OnRelease, kirim sinyal langsung saat dilepas
        ab.OnRelease += (self) => {
            if (recharge > 0f) self.Stock.Consume();
            if (triggerType == ActionPhase.OnRelease && self.Owner is ChainLord lord) {
                lord.Chain?.TriggerSignal(id, ActionPhase.OnRelease);
            }
        };

        return ab;
    }

}
