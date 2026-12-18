public enum ObjectiveMode { Continue, Or, And }
public enum ObjectiveState { Inactive, Active, Completed, Failed }
public enum CollectionSource { NPC, Market }
public enum MobElemental {
    Slime, Foxian,
    Undine,
    Cinderling, Wisper,
    Chillip,
    Terraworm, Mandrake,
    Sylph,
}
//

public enum DialogueExpression
{
    Idle, Happy, Angry, Talk, Shake, Jump,
    EnterLeft, EnterRight, ExitLeft, ExitRight,
}
public enum DialogueBranch { }
//
public enum Rarity {
    Common, Rare, Unique, Epic, Legend, Myth
}

public enum ElementType { Heat, Cold, Life, Death, Physical }
public enum DamageType { Direct, DoT, Weather }
public enum HitForm { None, Meele, Projectile, Area }
public enum ActionType { Passive, Basic, Skill, Spell, Ultimate, Additional, FollowUp, Counter }
//
public enum JobType { Adventurer, Hunter, Corporate }
public enum ArmamentCommandType {
    AttackTarget,   // Perintahkan armament menembak/menyerang ke arah Aim
    MoveToAim,      // Pindahkan/dash armament ke posisi Aim
    Overcharge,     // Berikan buff / tingkatkan attack speed sementara
    Detonate        // Ledakkan armament (Area Damage) lalu kembalikan ke pool
}