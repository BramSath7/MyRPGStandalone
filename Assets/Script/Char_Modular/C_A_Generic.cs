using UnityEngine;

public class C_A_Generic : AbilityCatalog {
    private static C_A_Generic _instance;
    public static new C_A_Generic Instance => _instance ??= new C_A_Generic();
    public override void Init() {
        base.Init();

        Register("Heal Instant", () => {
            var ability = new Ability {
                Data = new Ability_Data {

                },
                Stock = new GameStock {

                }
            };


            return ability;
        });
    }

}
