using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Module/Ability")]
public class Module_Ability : ScriptableObject {
    [Header("Identitas")]
    public string AbilityID;
    public string AbilityName;
    public int MaxLevel;
    public float Duration = 0f;
    public ElementType Element = ElementType.Physical;
    [Header("Cooldown & Stack Use")]
    public int MaxStock = 1;
    public float RechargeTime = 0f;
    [Header("Channel")]
    public bool CanChannel;
    public float MaxChannelTime;
    public int MaxChannelLevel;
    [Header("Phases")]
    public List<PhaseConfig> Phases = new();
    [System.Serializable] public struct PhaseConfig {
        public string Animation;
        public Sprite Icon;
        public string HitboxKey;
    }
    [Header("AIM")]
    public float minRangeAim;
    public float maxRangeAim;
    public bool LockTarget;
    private void OnEnable() {
        if (string.IsNullOrEmpty(AbilityID)) return;
        AbilityCatalog.Instance.Register(AbilityID, _ => Create());
    }

    // Membuat Ability murni tanpa butuh referensi Unit
    public Ability Create() {
        var ability = new Ability {
            Data = new Ability_Data {
                ID = AbilityID,
                Name = AbilityName,
                Duration = Duration,
                Element = Element,
                Phases = new List<Ability_Phase>()
            },
            level = new Level {
                MaxLevel = MaxLevel,
            },
            Stock = new GameStock {
                Max = MaxStock,
                RechargeTime = RechargeTime
            }, 
            Combo = new Ability_Combo {
                MaxCombo = Mathf.Max(1, Phases.Count),

            },
            Charge = new Ability_Charge { 
                Enabled = CanChannel,
                MaxLevel = MaxChannelLevel,
                MaxTime = MaxChannelTime,
            },
            Aim = new Ability_Aim { 
                MinRange = minRangeAim,
                MaxRange = maxRangeAim,
                LockTarget = LockTarget,
            },
        };

        // Simpan konfigurasi phase beserta HitboxKey-nya
        for (int i = 0; i < Phases.Count; i++) {
            var p = Phases[i];
            ability.Data.Phases.Add(new Ability_Phase {
                Animation = p.Animation,
                Icon = p.Icon
            });
        }

        // Ambil Hitboxes saat combat dimulai (saat Owner dan LoadedUnit sudah siap)
        ability.OnCombatStart += (self) => {
            if (self.Owner?.LoadedUnit == null) return;

            for (int i = 0; i < Phases.Count; i++) {
                string key = Phases[i].HitboxKey;
                if (!string.IsNullOrEmpty(key) && i < self.Data.Phases.Count) {
                    self.Data.Phases[i].Hitboxes = self.Owner.LoadedUnit.GetHitboxes(key);
                }
            }
        };

        return ability;
    }
}