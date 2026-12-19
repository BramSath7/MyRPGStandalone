using UnityEngine;

public static class HelperJob {
    // Ganti Module
    public static Unit GetAJob(this Unit reference, JobType type) {
        switch (type) {
            case JobType.Adventurer:
                reference.Abilities.AddAbility("", type);
                break;
        }

        return reference;
    }
    private static void ApplyAdventurer(this Unit reference) { }
    private static void ApplyMercenary(this Unit reference) { }
    private static void RemoveJobEffects(this Unit reference, JobType oldJob) {
        if (oldJob == JobType.None) return;
        reference.Abilities.RemoveAllAbilitiesFromSource(oldJob);
    }
}