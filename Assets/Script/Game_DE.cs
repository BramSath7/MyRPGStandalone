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
public enum ElementType { Heat, Cold, Life, Death, Physical }
public enum DamageType { Direct, DoT, Weather }
// CTX.Source = "Basic/Skill/Spell/Passive"
public enum ActionType { Passive, Basic, Skill, Spell, Ultimate, Additional, FollowUp, Counter }
//
public enum JobType { Adventurer, Hunter, Corporate }