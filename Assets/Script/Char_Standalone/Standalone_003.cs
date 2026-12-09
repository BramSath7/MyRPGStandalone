using UnityEngine;

public class Challenger: Unit {
    public Challenger() {
        Name = "";
        Stats.InitBase(new BaseStat {

        });
        Abilities.AddAbility("", this);
    }
}

public class Catalog_Challenger: AbilityCatalog {
    private static Catalog_Challenger _instance;
    public static new Catalog_Challenger Instance => _instance ??= new Catalog_Challenger();
    public override void Init() {
        base.Init();

        Register("Bullets", (owner) => {
            var ab = new Ability
            {
                Data = new Ability_Data
                {
                    ID = "bullet",
                    Name = "Electric Shoot",
                    Desc = "",
                    Cooldown = 1f
                }
            };

            // 1. Cukup register 1x di sini saat Attach
            ab.OnAttach += (a) => {
                if (GameCatalog.Instance.HasPrefab("ElectricBullet_Prefab", out var proj))
                {
                    a.Objs.RegisterProj("mainProj", proj, 3, 15);
                }
            };

            // 2. Spawn, pasang listener, lalu bersihkan saat kena target
            ab.OnRelease += (a) => {
                var proj = a.Objs.SpawnProj("mainProj", a.Owner.CurrentPos, Quaternion.identity);
                if (proj == null) return;

                System.Action<Collider2D> hitHandler = null;
                hitHandler = (col) => {
                    if (col.TryGetEnemy(a.Owner, out var target)) {
                        var ctx = new Context_Damage{
                            Attacker = a.Owner,
                            Target = target,
                            BaseDamage = a.Owner.Stats.Get("Attack").Value
                        };
                        target.HandleDamage(ctx);

                        proj.OnHit -= hitHandler;
                        a.Objs.ReleaseProj("mainProj", proj);
                    }
                };

                proj.OnHit += hitHandler;
                proj.Init(a.AIMHandle.LockedPos, a.AIMHandle.LockedDir, 8f, a.AIMHandle.LockedTarget);
            };

            return ab;
        });

        Register("Turrets", (owner) => {
            var ab = new Ability {
                Data = new Ability_Data { ID = "Turrets", Name = "Summon Turret", Cooldown = 3f },
                Aim = new Ability_Aim {
                    MaxRange = 7f
                }
            };
            ab.OnAttach += (abi) => {
                if (GameCatalog.Instance.HasPrefab("", out var prefab)) {
                    abi.Objs.RegisterArmament("eye", prefab, 2, 5);
                }
            };
            ab.OnRelease += (abi) => {
                var existing = abi.Objs.GetActiveArmament(0);
                if (existing != null) {
                    existing.transform.position = abi.AIMHandle.LockedPos;
                } else { abi.Objs.SpawnArmament("eye", abi.AIMHandle.LockedPos, Quaternion.identity); }
            };

            return ab;
        });
    }
}