using System;

public class CombatListenerExamples : Unit {
    private Action<Context_Damage> additionalDmgListener;
    private Action<Context_Damage> reflectListener;
    private Action<Context_Damage> lifestealListener;
    private Action<Context_Damage> stackOnHitListener;

    private void SetupCombatListeners() {
        // 1. ADDITIONAL DAMAGE (Saat karakter INI memukul musuh dengan serangan utama)
        additionalDmgListener = (ctx) => {
            if (ctx.Attacker != this) return; // Pastikan saya penyerangnya
            if (ctx.Additional) return;       // Jangan picu dari serangan tambahan lain

            if (ctx.Source == "Basic") {
                CalcDmg(new Context_Damage {
                    Attacker = this,
                    Target = ctx.Target,
                    Source = "BonusElectric",
                    Type = DamageType.Lightning,
                    BaseDamage = Attack.Value * 0.25f,
                    Additional = true,
                    Depth = ctx.Depth + 1
                });
            }
        };

        // 2. REFLECT / THORNS (Saat karakter INI dipukul oleh musuh)
        reflectListener = (ctx) => {
            if (ctx.Target != (IDamageable)this) return; // Pastikan saya korbannya
            if (ctx.Source == "Reflect") return;         // Anti-loop antar sesama Reflect

            if (ctx.Attacker != null && ctx.Attacker.IsAlive) {
                CalcDmg(new Context_Damage {
                    Attacker = this,
                    Target = ctx.Attacker.LoadedUnit,
                    Source = "Reflect",
                    Type = DamageType.Dark,
                    BaseDamage = ctx.FinalDmg * 0.3f, // Pantulkan 30% damage bersih
                    Additional = true,
                    Depth = ctx.Depth + 1
                });
            }
        };

        // 3. LIFESTEAL / VAMPIRISM (Memulihkan HP berdasarkan FinalDmg yang masuk)
        lifestealListener = (ctx) => {
            if (ctx.Attacker != this) return;
            if (ctx.FinalDmg <= 0f) return;

            float healAmount = ctx.FinalDmg * 0.15f; // Lifesteal 15%
            //Runtime.Health.ModifyCurrent(healAmount);
        };

        // 4. GAIN RESOURCE / STACK ON HIT (Dapat energi atau stack tiap kali menyerang)
        stackOnHitListener = (ctx) => {
            if (ctx.Attacker != this || ctx.Additional) return;

            if (ctx.Source == "Basic" || ctx.Source == "Skill") {
                //Syntesis.Regen(1f);
            }
        };
    }
}
