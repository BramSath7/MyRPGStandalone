using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ChainLord : Unit {
    [Header("Hand Branch Abilities")]
    public Ability HandStrike;  // Basic > Skill
    public Ability HandAura;    // Basic > Spell
    public Ability HandBlast;   // Basic > Ultimate

    [Header("Leg Branch Abilities")]
    public Ability LegStrike;   // Skill > Basic
    public Ability Step;        // Skill > Skill  
    public Ability LegBlast;    // Skill > Ultimate

    [Header("Tier 3 Finisher Abilities")]
    public Ability AuraBlast;   // Basic > Spell > Ultimate 
    public Ability StepStrike;  // Skill > Skill > Basic 
    //
    public Unit_Chain Chain;
    public override void OnInstance(int level = 1) {
        Name = "002_ChainMaster";
        LevelProgress.SetLevel(level);

        // 1. Base Abilities (ROOT)
        Abilities.Basic = new Ability {
            Data = new Ability_Data {
                ID = "combo_hand",
                Phases = new List<Ability_Phase> {
                    new Ability_Phase {
                        Animation = "",
                        Icon = GameCatalog.Instance.GetAsset<Sprite>("")
                    }
                }
            },
            Stock = new GameStock { Max = 1, RechargeTime = 2f }
        };
        Abilities.Skill = new Ability {
            Data = new Ability_Data {
                ID = "combo_leg",
                Phases = new List<Ability_Phase> {
                    new Ability_Phase {
                        Animation = "",
                        Icon = GameCatalog.Instance.GetAsset<Sprite>("")
                    }
                }
            },
            Stock = new GameStock { Max = 1, RechargeTime = 2f }
        };
        Abilities.Spell = new Ability {
            Data = new Ability_Data { ID = "elemental" },
            Stock = new GameStock { Max = 1, RechargeTime = 4f }
        };
        Abilities.Ultimate = new Ability {
            Data = new Ability_Data { ID = "qi" },
            Stock = new GameStock { Max = 1, RechargeTime = 5f }
        };

        // 2. Buat semua Ability Signature & Setup Chain
        CreateSignature();
        SetupChain();
    }

    private void CreateSignature() {
        // Hand Branch
        HandStrike = new Ability { Data = new Ability_Data { ID = "hand_strike" } };
        HandAura = new Ability { Data = new Ability_Data { ID = "hand_aura" } };
        HandBlast = new Ability { Data = new Ability_Data { ID = "hand_blast" } };

        // Leg Branch
        LegStrike = new Ability { Data = new Ability_Data { ID = "leg_strike" } };
        Step = new Ability { Data = new Ability_Data { ID = "step" } };
        LegBlast = new Ability { Data = new Ability_Data { ID = "leg_blast" } };

        // Tier 3 Finishers
        AuraBlast = new Ability { Data = new Ability_Data { ID = "aura_blast" } };
        StepStrike = new Ability { Data = new Ability_Data { ID = "step_strike" } };
    }

    private void SetupChain() {
        Chain = new Unit_Chain(this, windowDuration: 3f);
        // =================================================================
        // JALUR 1: PEMBUKA BASIC ("combo_hand") -> NODE "HAND_OPEN"
        // =================================================================
        // Membuka: Skill (HandStrike), Spell (HandAura), Ultimate (HandBlast)
        Chain.Link("ROOT", new ChainBranch {
            RequiredTrigger = "combo_hand",
            Type = ChainTrigger.OnHit, // Ganti OnRelease jika ingin tetap lanjut meski meleset
            TargetNodeID = "HAND_OPEN",
            WindowDuration = 3f,
            NextSkill = HandStrike,
            NextSpell = HandAura,
            NextUltimate = HandBlast
        });
        // Basic > Skill (HandStrike) -> Membuka Ultimate (AuraBlast)
        Chain.Link("HAND_OPEN", new ChainBranch {
            RequiredTrigger = "hand_aura",
            Type = ChainTrigger.OnRelease,
            TargetNodeID = "HAND_TIER2",
            WindowDuration = 2.5f,
            NextUltimate = AuraBlast
        });
        // =================================================================
        // JALUR 2: PEMBUKA SKILL ("combo_leg") -> NODE "LEG_OPEN"
        // =================================================================
        // Membuka: Basic (LegStrike), Skill (Step), Ultimate (LegBlast)
        Chain.Link("ROOT", new ChainBranch {
            RequiredTrigger = "combo_leg",
            Type = ChainTrigger.OnHit,
            TargetNodeID = "LEG_OPEN",
            WindowDuration = 3f,
            NextBasic = LegStrike,
            NextSkill = Step,
            NextUltimate = LegBlast
        });
        // Skill > Skill (Step) -> Membuka Basic (StepStrike)
        Chain.Link("LEG_OPEN", new ChainBranch {
            RequiredTrigger = "step",
            Type = ChainTrigger.OnRelease,
            TargetNodeID = "LEG_TIER2",
            WindowDuration = 2.5f,
            NextBasic = StepStrike
        });
        // =================================================================
        // JALUR 3: FINISHER CONVERGING (Menutup Chain setelah jurus akhir)
        // =================================================================
        Chain.Link("HAND_TIER2",new ChainBranch {
            RequiredTrigger = "aura_blast",
            Type = ChainTrigger.OnRelease,
            TargetNodeID = "ROOT",
            WindowDuration = 0f
        });
        Chain.Link("LEG_TIER2", new ChainBranch {
            RequiredTrigger = "step_strike",
            Type = ChainTrigger.OnRelease,
            TargetNodeID = "ROOT",
            WindowDuration = 0f
        });
    }

    public override void OnCombatStart() {
        Chain?.Reset();
        Sync(ElementType.Heat);

        // Bind Events
        Abilities.Basic.OnRelease += OnBasicRelease;
        Abilities.Skill.OnRelease += OnSkillRelease;
        Abilities.Spell.OnRelease += OnSpellRelease;
        Abilities.Ultimate.Charge.OnChargingUpdate += OnUltimateChannel;

        HandAura.OnRelease += OnAbilityChainRelease;
        Step.OnRelease += OnAbilityChainRelease;
        AuraBlast.OnRelease += OnAbilityChainRelease;
        StepStrike.OnRelease += OnAbilityChainRelease;
    }

    public override void OnCombatEnd() {
        Chain?.Reset();

        // Unbind Events
        Abilities.Basic.OnRelease -= OnBasicRelease;
        Abilities.Skill.OnRelease -= OnSkillRelease;
        Abilities.Spell.OnRelease -= OnSpellRelease;
        Abilities.Ultimate.Charge.OnChargingUpdate -= OnUltimateChannel;

        HandAura.OnRelease -= OnAbilityChainRelease;
        Step.OnRelease -= OnAbilityChainRelease;
        AuraBlast.OnRelease -= OnAbilityChainRelease;
        StepStrike.OnRelease -= OnAbilityChainRelease;
    }

    // =================================================================
    // SIGNAL HANDLERS
    // =================================================================
    private void OnBasicRelease(Ability ability)
    {
        Chain?.TriggerSignal(ability.Data.ID, ChainTrigger.OnRelease);
    }

    private void OnSkillRelease(Ability ability)
    {
        Chain?.TriggerSignal(ability.Data.ID, ChainTrigger.OnRelease);
    }

    private void OnAbilityChainRelease(Ability ability)
    {
        Chain?.TriggerSignal(ability.Data.ID, ChainTrigger.OnRelease);
    }

    // Panggil method ini di dalam Hitbox Handler masing-masing ability saat mengenai musuh
    public void NotifyAbilityHit(Ability ability)
    {
        Chain?.TriggerSignal(ability.Data.ID, ChainTrigger.OnHit);
    }

    private void OnSpellRelease(Ability ability)
    {
        var currentEle = Abilities.Spell.Data.Element;
        switch (currentEle)
        {
            case ElementType.Heat: Sync(ElementType.Cold); break;
            case ElementType.Cold: Sync(ElementType.Life); break;
            case ElementType.Life: Sync(ElementType.Death); break;
            case ElementType.Death: Sync(ElementType.Heat); break;
        }
    }

    private void Sync(ElementType nextEle) {
        // Base
        Abilities.Basic.Data.Element = nextEle;
        Abilities.Skill.Data.Element = nextEle;
        Abilities.Spell.Data.Element = nextEle;
        Abilities.Ultimate.Data.Element = nextEle;

        // Hand Branch
        HandStrike.Data.Element = nextEle;
        HandAura.Data.Element = nextEle;
        HandBlast.Data.Element = nextEle;

        // Leg Branch
        LegStrike.Data.Element = nextEle;
        Step.Data.Element = nextEle;
        LegBlast.Data.Element = nextEle;

        // Tier 3
        AuraBlast.Data.Element = nextEle;
        StepStrike.Data.Element = nextEle;
    }
    private void OnUltimateChannel() {
        LoadedUnit.AnimBody(CurrentDir, "Channel");
        Stats.Get<GamePoint>("QI").Regen(5f);
    }
}
