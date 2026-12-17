using UnityEngine;

public class TechMancer : AbilityCatalog {
    private static TechMancer _instance;
    public static new TechMancer Instance => _instance ??= new TechMancer();

    public override void Init() {
        base.Init();

        // --- 1. BULLETS (Existing) ---
        Register("Bullets", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "bullet", Name = "Electric Shoot" },
                Stock = new GameStock { Max = 5, RechargeTime = 0.75f }
            };
            ab.OnAttach += (a) => { a.Objs.TryRegisterProj("mainProj", "ElectricBullet_Prefab", 3, 15); };
            ab.OnDetach += (a) => { a.Objs.UnbindAll(); };
            ab.OnRelease += (a) => {
                var proj = a.Objs.SpawnProj("mainProj", a.Owner.CurrentPos, Quaternion.identity);
                if (proj == null) return;
                proj.MaxRadius = (a.Owner.Stats.Get("MovSpeed")?.Value * 1.5f) ?? 15f;
                proj.OnHit += (col) => {
                    if (col.TryGetEnemy(a.Owner, out var target)) {
                        var ctx = new Context_Damage {
                            Attacker = a.Owner,
                            Target = target,
                            BaseDamage = a.Owner.Stats.Get("Attack").Value * (0.5f * a.level.CurrentLevel)
                        };
                        a.Owner.CalcDmg(ctx);
                    }
                };
                proj.Init(a.Owner.CurrentPos, a.AIMDir, 8f, a.Aim.Handle.LockedTarget);
                a.Stock.Consume();
            };
            return ab;
        });
        // --- 2. TURRETS (Fixed Case-Sensitivity "Eye") ---
        Register("Turrets", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "Turrets", Name = "Summon Turret" },
                Aim = new Ability_Aim { MaxRange = 7f },
                Stock = new GameStock { Max = 5, RechargeTime = 3f }
            };
            ab.OnAttach += (abi) => { abi.Objs.TryRegisterArmament("Eye", "TurretEye_Prefab", 2, 5); };
            ab.OnDetach += (abi) => { abi.Objs.UnbindAll(); };
            ab.OnRelease += (abi) => {
                var existing = abi.Objs.GetActive<S_Obj_Armanent>();
                if (existing != null) {
                    existing.transform.position = abi.Aim.Handle.LockedPos;
                }
                else {
                    abi.Objs.SpawnArmament("Eye", abi.Aim.Handle.LockedPos, Quaternion.identity);
                    abi.Stock.Consume();
                }
            };
            return ab;
        });
        // --- 3. TESLA RELAY (Sinergi Beam ke Turret/Partner Aktif) ---
        Register("TeslaRelay", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "tesla_relay", Name = "Tesla Relay", Duration = 0.25f },
                Stock = new GameStock { Max = 2, RechargeTime = 4f }
            };
            ab.OnAttach += (a) => { a.Objs.TryRegisterProj("relayBeam", "TeslaBeam_Prefab", 1, 3); };
            ab.OnDetach += (a) => { a.Objs.UnbindAll(); };
            ab.OnRelease += (a) => {
                // Cari Turret aktif dari ability Turrets milik Owner
                var turretAb = a.Owner.Abilities.GetAbility("Turrets"); // Sesuaikan getter ability Anda
                var turret = turretAb?.Objs.GetActive<S_Obj_Armanent>();
                if (turret == null) return;

                Vector2 startPos = a.Owner.CurrentPos;
                Vector2 targetPos = turret.transform.position;
                Vector2 dir = (targetPos - startPos).normalized;
                float dist = Vector2.Distance(startPos, targetPos);

                var beam = a.Objs.SpawnProj("relayBeam", startPos, Quaternion.identity);
                if (beam == null) return;

                beam.MaxRadius = dist;
                beam.MaxDuration = 0.25f;
                beam.OnHit += (col) => {
                    if (col.TryGetEnemy(a.Owner, out var target))
                    {
                        float atk = a.Owner.Stats.Get("Attack")?.Value ?? 0f;
                        a.Owner.CalcDmg(new Context_Damage
                        {
                            Attacker = a.Owner,
                            Target = target,
                            BaseDamage = atk * (1.2f * Mathf.Max(1, a.level.CurrentLevel))
                        });
                    }
                };
                beam.Init(startPos, dir, 0f, null); // Kecepatan 0 jika berbentuk garis/line
                a.Stock.Consume();
            };
            return ab;
        });
        // --- 4. EMP MINE (Ranjau Stun di Titik Aim) ---
        Register("EMPMine", () => {
            var ab = new Ability
            {
                Data = new Ability_Data { ID = "emp_mine", Name = "EMP Gravity Mine" },
                Aim = new Ability_Aim { MaxRange = 6f },
                Stock = new GameStock { Max = 3, RechargeTime = 4.5f }
            };

            ab.OnAttach += (a) => {
                a.Objs.TryRegisterProj("mineProj", "EMPMine_Prefab", 3, 6);
                a.Objs.TryRegister<Obj_Bomb>("bomb", "Obj_Bomb", 3, 6);
            };

            ab.OnDetach += (a) => {
                a.Objs.UnbindAll();
            };

            ab.OnRelease += (a) => {
                if (a.Owner == null) return;
                var mine = a.Objs.SpawnProj("mineProj", a.Aim.Handle.LockedPos, Quaternion.identity);
                if (mine == null) return;
                mine.MaxDuration = 8f;
                float atk = a.Owner.Stats.Get("Attack")?.Value ?? 0f;
                mine.OnHit += (col) => {
                    if (!col.TryGetEnemy(a.Owner, out var target)) return;
                    var bomb = a.Objs.Spawn<Obj_Bomb>("bomb", mine.transform.position, Quaternion.identity);
                    if (bomb != null) {
                        bomb.Init(new Context_Damage {
                            Attacker = a.Owner,
                            Target = target,
                            BaseDamage = atk * 0.8f
                        }, hideVisual: false);
                    }
                    if (col.TryGetBuffable(a.Owner, false, out var buffable)) {
                        buffable.ApplyBuff(new Buff_Inst("Stun", 1.5f));
                    }
                };

                mine.Init(a.Aim.Handle.LockedPos, Vector2.zero, 0f, null);
                a.Stock.Consume();
            };

            return ab;
        });

        // --- 5. RAILGUN (Channeling / Sniper Piercing) ---
        Register("Railgun", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "railgun", Name = "Hyper Railgun" },
                Charge = new Ability_Charge { Enabled = true, MaxTime = 2f, MaxLevel = 3 },
                Stock = new GameStock { Max = 1, RechargeTime = 6f }
            };
            ab.OnAttach += (a) => { a.Objs.TryRegisterProj("railProj", "RailgunBeam_Prefab", 1, 2); };
            ab.OnDetach += (a) => { a.Objs.UnbindAll(); };
            ab.OnRelease += (a) => {
                var beam = a.Objs.SpawnProj("railProj", a.Owner.CurrentPos, Quaternion.identity);
                if (beam == null) return;

                int chargeLvl = Mathf.Max(1, a.Charge.CurrentLevel);
                beam.MaxRadius = 12f + (chargeLvl * 3f); // Jangkauan bertambah tiap level charge

                beam.OnHit += (col) => {
                    if (col.TryGetEnemy(a.Owner, out var target)) {
                        float atk = a.Owner.Stats.Get("Attack")?.Value ?? 0f;
                        a.Owner.CalcDmg(new Context_Damage {
                            Attacker = a.Owner,
                            Target = target,
                            BaseDamage = atk * (1.0f + 0.75f * chargeLvl)
                        });
                    }
                };
                beam.Init(a.Owner.CurrentPos, a.AIMDir, 22f, null);
                a.Stock.Consume();
            };
            return ab;
        });
        // --- 6. OVERCLOCK (Buff Attack Speed + Pulihkan Stock Bullets) ---
        Register("Overclock", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "overclock", Name = "System Overclock", Duration = 4f },
                Stock = new GameStock { Max = 1, RechargeTime = 10f }
            };
            ab.OnRelease += (a) => {
                // Pasang buff Overclock ke TechMancer
                a.Owner.HandleBuff(new Buff_Inst("Overclock_AtkSpeed", 4f));

                // Pulihkan langsung 2 peluru pada ability Bullets
                var bulletAb = a.Owner.Abilities.GetAbility("bullet");
                bulletAb?.Stock.Add(2);

                a.Stock.Consume();
            };
            return ab;
        });
        // --- 7. MAGNETIC BLINK (Teleportasi ke Posisi Turret Aktif) ---
        Register("MagneticBlink", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "mag_blink", Name = "Phase Swap" },
                Stock = new GameStock { Max = 2, RechargeTime = 5f }
            };
            ab.OnRelease += (a) => {
                var turretAb = a.Owner.Abilities.GetAbility("Turrets");
                var turret = turretAb?.Objs.GetActive<S_Obj_Armanent>();
                if (turret == null) return;

                // Tukar posisi TechMancer dengan Turret aktif
                Vector2 oldPlayerPos = a.Owner.CurrentPos;
                Vector2 turretPos = turret.transform.position;

                a.Owner.CurrentPos = turretPos;
                if (a.Owner.LoadedUnit != null) {
                    a.Owner.LoadedUnit.transform.position = turretPos;
                }
                turret.transform.position = oldPlayerPos;

                a.Stock.Consume();
            };
            return ab;
        });
        // --- 8. BOMB 
        Register("PlantBomb", () => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "plant_bomb", Name = "Plant Bomb" },
                Aim = new Ability_Aim { MaxRange = 6f },
                Stock = new GameStock { Max = 3, RechargeTime = 4.5f }
            };

            ab.OnAttach += (a) => {
                a.Objs.TryRegisterProj("bomb", "Obj_Bomb", 3, 6);
            };

            ab.OnDetach += (a) => {
                a.Objs.UnbindAll();
            };

            ab.OnRelease += (a) => {
                var bomb = a.Objs.SpawnProj("bomb", a.Aim.Handle.LockedPos, Quaternion.identity);
                if (bomb == null) return;

                bomb.MaxDuration = 8f;
                bomb.OnHit += (col) => {
                    if (col.TryGetEnemy(a.Owner, out var target))
                    {
                        float atk = a.Owner.Stats.Get("Attack")?.Value ?? 0f;
                        a.Owner.CalcDmg(new Context_Damage
                        {
                            Attacker = a.Owner,
                            Target = target,
                            BaseDamage = atk * 0.8f
                        });
                    }
                };

                bomb.Init(a.Aim.Handle.LockedPos, Vector2.zero, 0f, null);
                a.Stock.Consume();
            };

            return ab;
        });

    }
}
