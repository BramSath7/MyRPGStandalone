using UnityEngine;

public class TechMancer : AbilityCatalog {
    private static TechMancer _instance;
    public static new TechMancer Instance => _instance ??= new TechMancer();

    public override void Init() {
        base.Init();
        // --- 1. BULLETS ---
        Register("Bullets", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data {
                    ID = "bullet",
                    Name = "Electric Shoot",
                    Desc = "",
                }, 
                Stock = new GameStock {
                    Max = 5, RechargeTime = 0.75f
                }
            };
            ab.OnAttach += (a) => { a.Objs.TryRegisterProj("mainProj", "ElectricBullet_Prefab", 3, 15); };
            ab.OnDetach += (a) => { a.Objs.UnbindAll(); };
            ab.OnRelease += (a) => {
                var proj = a.Objs.SpawnProj("mainProj", a.Owner.CurrentPos, Quaternion.identity);
                if (proj == null) return;
                proj.MaxRadius = (a.Owner.Stats.Get("MovSpeed")?.Value * 1.5f ) ?? 15f;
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
                proj.Init(a.Owner.CurrentPos, a.Owner.CurrentDir, 8f, a.AIMHandle.LockedTarget);
                a.Stock.Consume();
            };
            return ab;
        });
        // --- 2. TURRETS ---
        Register("Turrets", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "Turrets", Name = "Summon Turret" },
                Aim = new Ability_Aim { MaxRange = 7f },
                Stock = new GameStock { Max = 5, RechargeTime = 3f }
            };

            ab.OnAttach += (abi) => { abi.Objs.TryRegisterArmament("Eye", "TurretEye_Prefab", 2, 5); };
            ab.OnDetach += (abi) => { abi.Objs.UnbindAll(); };
            ab.OnRelease += (abi) => {
                var existing = abi.Objs.GetActiveArmament(0);
                if (existing != null) {
                    existing.transform.position = abi.AIMHandle.LockedPos;
                }
                else {
                    abi.Objs.SpawnArmament("eye", abi.AIMHandle.LockedPos, Quaternion.identity);
                }
            };

            return ab;
        });
        // --- 3. PARTNERS ---
        Register("Partners", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data  {
                    ID = "Partners",
                    Name = "Summon Partner"
                }, 
                Stock = new GameStock { Max = 1, RechargeTime = 5f }
            };

            ab.OnAttach += (abi) => {
                abi.Objs.TryRegisterPartner("partner", "Partner_Prefab", 1, 3);
            };

            ab.OnDetach += (abi) => {
                abi.Objs.UnbindAll();
            };

            return ab;
        });
        // --- 4. ORBITAL ---
        Register("OrbitalShield", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data {
                    ID = "orbital",
                    Name = "Electric Orbit",
                    Desc = "Memunculkan 3 bola listrik yang mengitari karakter."
                },
                Stock = new GameStock {
                    Max = 1,
                    RechargeTime = 6f
                }
            };
            ab.OnAttach += (a) => { a.Objs.TryRegisterProj("orbProj", "ElectricOrb_Prefab", 3, 9); };
            ab.OnDetach += (a) => { a.Objs.UnbindAll(); };
            ab.OnRelease += (a) => {
                a.Objs.ReleaseAllProjs();
                int orbCount = 3;
                float radius = 2.5f;
                float angularSpeed = 180f;
                float duration = 5f;
                int spawnedCount = 0;

                for (int i = 0; i < orbCount; i++) {
                    var proj = a.Objs.SpawnProj("orbProj", a.Owner.CurrentPos, Quaternion.identity);
                    if (proj == null) continue;
                    spawnedCount++;
                    proj.MaxDuration = duration;
                    proj.OnHit += (col) => {
                        if (col.TryGetEnemy(a.Owner, out var target)) {
                            float atk = a.Owner.Stats.Get("Attack")?.Value ?? 0f;
                            int lvl = a.level != null ? Mathf.Max(1, a.level.CurrentLevel) : 1;

                            var ctx = new Context_Damage {Attacker = a.Owner, Target = target, BaseDamage = atk * (0.4f * lvl)};
                            a.Owner.CalcDmg(ctx);
                        }
                    };

                    float startAngle = (360f / orbCount) * i;
                    proj.InitOrbit((ITargetable)a.Owner.LoadedUnit, a.Owner.CurrentPos, radius, angularSpeed, startAngle, false, 0.5f);
                }

                if (spawnedCount > 0) {
                    a.Stock.Consume();
                }
            };
        return ab;
        });

    }
}
