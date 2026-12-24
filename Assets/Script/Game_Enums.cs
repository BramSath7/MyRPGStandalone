public enum ObjectiveMode { Continue, Or, And }
public enum ObjectiveState { Inactive, Active, Completed, Failed }
public enum CollectionSource { NPC, Market, Cultivation, World }
public enum MobElemental {
    Slime, Foxian, Dragon, 
    Undine,
    Cinderling, Wisper, Phoenix,
    Chillip,
    Terraworm, Mandrake,
    Sylph,
}
//
public enum DialogueExpression {
    Idle, Happy, Angry, Talk, Shake, Jump,
    EnterLeft, EnterRight, ExitLeft, ExitRight,
}
public enum DialogueBranch { }
//
public enum JobType { None, Adventurer, Hunter, Corporate, Mercenary, Scholar, Outlaw }
public enum JobLife { None, Alchemist, Smith, Courir, Farmer, Miner, Chef, Artisan, Merchant }
public enum Combat_Role { Offensive, Defensive, Utility, }
public enum CombatType { None, Attacker, Defender, Support, Controller, Specialist }
public enum CombatJob { None, Warrior, Mage, Guardian, Medic, Rogue }
public enum CombatStyle { None, Wielder, Martial, Engineer, Channeler } 
// 
public enum Rarity { Common, Rare, Unique, Epic, Legend, Myth }
public enum ElementType { Heat, Cold, Life, Death, Physical }
public enum PhysicType { Thermal, Sonic, Gravity, Kinetic, Electromagnetic }
// 
public enum ItemType { Consumable, Material, Quest, Currency, Blueprint, Seed, Equipment, }
public enum EquipmentType { None, Weapon, Armor, Accessory, Relic, Gadget }
public enum ConsumableType { None, Ration, Potion, Gel, Injector, Throwable, Deployable, ScrollRune, Container }
public enum BlueprintType { None, Crafting, Facility, Alchemy, Gear, }
public enum MaterialOrigin { None, Mineral, Botanical, Zoological, Synthetic }
public enum MaterialCore { None, Carbon, Iron, Silica, Calcium, Sulfur }
public enum MaterialPhysic { None, Fiber, Liquid, Gas, Powder, Solid, Crystal }
public enum ChemicalType { Neutral, Acidic, Alkaline, Volatile, Adhesive }


//
public enum FacilityType {
    Extractor, Processor, Logistics, Storage,
    Socialize, Habitation, Medical,
    Generator, Command, Research,
    Defense, Beacon
}
//
public enum DamageType { Direct, DoT, Weather }
public enum HitForm { None, Melee, Projectile, Area }
public enum ActionType { Passive, Basic, Skill, Spell, Ultimate, Additional, FollowUp, Counter }
public enum ForceType { Dash, Blink, Knockback, Pull }
//
public enum ArmamentCommandType { AttackTarget, MoveToAim, Overcharge, Detonate }
public enum CharState { Idle, Moving, Died, Casting }
[System.Flags]
public enum ControllState {
    None = 0,
    Immobilized = 1 << 0, // Tidak bisa jalan sendiri (Root)
    Silenced = 1 << 1, // Tidak bisa pakai skill
    KnockedBack = 1 << 2, // Sedang terpental/ditarik (dari IForceable)
    Unstoppable = 1 << 3, // Kebal CC & Kebal Force (Super Armor)
    Stunned = 1 << 4
}

public enum ActionPhase {
    OnChannel, OnRelease, OnCancel,
    OnActive, OnActiveInterval, OnActiveEnd,
    OnMeleeHit, OnProjHit, OnAreaHit, OnKill,
    OnCombo, OnAttacked
}
public enum BuffType {
    BoostStat, Shield, Block, Invulnerable,  
    DoT, HoT,
    Control, 
    ModifyDamage, AdditionalHit, ReflectDamage, Lifesteal, DetonateOnHit,  
    Cleanse 
}

public enum StackMode { Linear, Percentage, Additive }
public enum AimType { Self, Directional, Ground, Locktarget }
public enum SelectType { Player, Enemy }
public enum SelectGroup { Self, Other, All }
public enum ForceSubject {
    Self,       // Menggerakkan Owner sendiri (Dash, Backstep, Blink, Shadowstep)
    HitTarget,  // Menggerakkan musuh yang terkena Hit (saat OnMeleeHit / OnProjHit / OnAreaHit)
    LockTarget, // Menggerakkan target yang sedang terkunci di Aim
    Area        // Menggerakkan semua target dalam radius (Vortex / Radial Knockback)
}
public enum ForceDirection
{
    AimDir,         // Searah aim / hadap Owner (Dash maju / Directional Push)
    AwayFromAim,    // Berlawanan arah aim Owner (Backstep)
    AwayFromOrigin, // Menjauhi titik pusat Owner / Aim (Radial Knockback)
    ToOrigin,       // Menuju titik pusat Owner / Aim (Pull / Vortex)
    ToLockTarget,   // Maju mendekati target terkunci (Gap Closer)
    BehindTarget    // Muncul di belakang punggung target terkunci (Shadowstep)
}

public enum CounterTriggerMode { OnBlockedOrParry, OnDamaged, Both }
public enum MobState { Idle, Chase, Attack, Dead }
public enum CooldownTargetScope
{
    ThisAbility,     // Mengubah cooldown/stock ability ini sendiri
    ByAbilityID,     // Mengubah cooldown/stock ability spesifik berdasarkan TargetAbilityID
    AllEquipped      // Mengubah cooldown/stock semua ability milik Owner (Basic, Skill, Spell, Ult, ActiveSlot)
}

public enum CooldownAction
{
    ReduceFlat,      // Kurangi sisa timer cooldown sebesar Value detik (misal: 1.5f)
    ReducePercent,   // Kurangi sisa timer cooldown sebesar Value % (misal: 0.25f = 25%)
    ResetFull,       // Reset cooldown penuh / langsung siap dipakai
    AddStock         // Tambah jumlah charge/stock secara instan sebanyak (int)Value
}
public enum ComboFlowAction
{
    AdvanceNext,     // Lanjut ke step combo berikutnya (Advance())
    JumpToIndex,     // Langsung lompat ke TargetIndex sekarang (Advance(TargetIndex))
    SetForcedNext,   // Paksa combo berikutnya ke TargetIndex saat dipicu (SetForced(TargetIndex))
    ResetToZero,     // Reset combo kembali ke 0 (Reset())
    ConsumeAmount    // Kurangi Current combo sebanyak Amount (Consume(Amount))
}
public enum ResourceGainMode { Flat, MaxPercent, StatScaling, DamageDealtPercent }
public enum EquipType { Head, Body, Primary, Secondary, Accesories, Gloves, Boots, None }
public enum EqupHead { }