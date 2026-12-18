using UnityEngine;

[System.Serializable]
public class StatConfig {
    public string StatKey = "CritRate";
    public float BaseFlat = 0f;
    public float BaseMulti = 1f;

    [Header("Modifier Awal (Opsional)")]
    public bool ApplyModifier = false;
    public float ModValue = 0f;
    public bool IsPercent = false;

    public GameStat RegisterTo(Unit owner, string sourceID = "")
    {
        if (owner?.Stats == null || string.IsNullOrEmpty(StatKey)) return null;

        var stat = owner.Stats.RegisterStat(StatKey, BaseFlat, BaseMulti);
        if (ApplyModifier && !Mathf.Approximately(ModValue, 0f))
        {
            string modId = string.IsNullOrEmpty(sourceID) ? $"Reg_{StatKey}" : sourceID;
            owner.Stats.AddMod(StatKey, new StatModifier(modId, StatKey, ModValue, IsPercent));
        }
        return stat;
    }

    public void UnregisterFrom(Unit owner, string sourceID = "")
    {
        if (owner?.Stats == null || string.IsNullOrEmpty(StatKey)) return;

        if (ApplyModifier)
        {
            string modId = string.IsNullOrEmpty(sourceID) ? $"Reg_{StatKey}" : sourceID;
            owner.Stats.RemoveMod(StatKey, modId);
        }
        owner.Stats.UnregisterStat(StatKey);
    }
}
