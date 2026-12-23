using UnityEngine;
[System.Serializable]
public class TerrainApply : EffectConfig {
    public PhenomenonType Type;
    public string ResourceID = "IronOre";
    public float yield = 1f;
    public int Amount = 500;
    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (setupPhase == ActionPhase.OnChannel) {
            ability.OnBeginCast += StartChannelHighlight;
            ability.OnActiveUpdate += UpdateChannelHighlight;
            ability.OnRelease += StopChannelHighlight;
            ability.OnCancel += StopChannelHighlight;
        }
        if (setupPhase == ActionPhase.OnRelease) {
            ability.OnRelease += SetPhenomenon;
        }
    }
    private void StartChannelHighlight(Ability ability)
        => UpdateChannelHighlight(ability);
    private void UpdateChannelHighlight(Ability ability)  {
        if (Facility_System.Instance == null) return;
        Vector3 targetWorld = ability.Aim.GetTargetPos(ability.Owner.CurrentPos);
        Vector3Int cellPos = Facility_System.Instance.grid.WorldToCell(targetWorld);
        Vector2Int gridPos = new Vector2Int(cellPos.x, cellPos.y);

        bool isValid = IsSlotValidForPhenomenon(gridPos);
        TerrainPreviewHighlight.Instance.ShowAtCell(cellPos, isValid);
    }
    private void StopChannelHighlight(Ability ability) {
        if (TerrainPreviewHighlight.Instance != null)
            TerrainPreviewHighlight.Instance.Hide();
    }
    private void SetPhenomenon(Ability ability) {
        Vector3Int cellPos = Facility_System.Instance.grid.WorldToCell(ability.Aim.GetTargetPos(ability.Owner.CurrentPos));
        Vector2Int gridPos = new Vector2Int(cellPos.x, cellPos.y);

        BaseSlot existingSlot = Facility_System.Instance.GetSlotAt(gridPos);
        if (existingSlot != null && (existingSlot.isOccupied || existingSlot.Req != PhenomenonType.None)) return;

        EnvironmentNode synteticNode = new EnvironmentNode {
            Type = Type,
            ResourceID = ResourceID,
            YieldMultiplier = yield,
            RemainingAmount = Amount,

        };
        Facility_System.Instance.SetEnvironmentNodeAt(gridPos, synteticNode);
    }
    private bool IsSlotValidForPhenomenon(Vector2Int gridPos) {
        if (!Facility_System.Instance.GetCurrentBaseBounds().Contains(gridPos)) return false;
        BaseSlot existingSlot = Facility_System.Instance.GetSlotAt(gridPos);
        if (existingSlot != null && (existingSlot.isOccupied || existingSlot.Req != PhenomenonType.None))
            return false;
        return true;
    }
}
[System.Serializable]
public class TerrainCleanse : EffectConfig {
    [Tooltip("Jika true, tetap bisa membersihkan node meski ada facility di atasnya")]
    public bool allowOccupiedSlot = false;
    [Tooltip("Jika bukan None, hanya bisa membersihkan tipe fenomena tertentu")]
    public PhenomenonType targetFilter = PhenomenonType.None;
    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex) {
        if (setupPhase == ActionPhase.OnChannel) {
            ability.OnBeginCast += StartChannelHighlight;
            ability.OnActiveUpdate += UpdateChannelHighlight;
            ability.OnRelease += StopChannelHighlight;
            ability.OnCancel += StopChannelHighlight;
        }
        if (setupPhase == ActionPhase.OnRelease) {
            ability.OnRelease += CleansePhenomenon;
        }
    }
    private void StartChannelHighlight(Ability ability) => UpdateChannelHighlight(ability);
    private void UpdateChannelHighlight(Ability ability) {
        if (Facility_System.Instance == null || TerrainPreviewHighlight.Instance == null) return;

        Vector3 targetWorld = ability.Aim.GetTargetPos(ability.Owner.CurrentPos);
        Vector3Int cellPos = Facility_System.Instance.grid.WorldToCell(targetWorld);
        Vector2Int gridPos = new Vector2Int(cellPos.x, cellPos.y);

        bool isValid = IsSlotCleanseable(gridPos);
        TerrainPreviewHighlight.Instance.ShowAtCell(cellPos, isValid);
    }
    private void StopChannelHighlight(Ability ability) {
        if (TerrainPreviewHighlight.Instance != null)
            TerrainPreviewHighlight.Instance.Hide();
    }
    private void CleansePhenomenon(Ability ability) {
        if (Facility_System.Instance == null) return;

        Vector3Int cellPos = Facility_System.Instance.grid.WorldToCell(ability.Aim.GetTargetPos(ability.Owner.CurrentPos));
        Vector2Int gridPos = new Vector2Int(cellPos.x, cellPos.y);

        if (!IsSlotCleanseable(gridPos)) return;

        // Bersihkan node dari slot (pastikan helper ini atau slot.node = null ada di Facility_System)
        BaseSlot slot = Facility_System.Instance.GetSlotAt(gridPos);
        if (slot != null) {
            slot.node = null;
            // Opsional: Hancurkan prefab visual node yang menempel di gridPos ini
        }
    }
    private bool IsSlotCleanseable(Vector2Int gridPos) {
        if (!Facility_System.Instance.GetCurrentBaseBounds().Contains(gridPos)) return false;

        BaseSlot slot = Facility_System.Instance.GetSlotAt(gridPos);
        if (slot == null || slot.Req == PhenomenonType.None) return false;
        if (!allowOccupiedSlot && slot.isOccupied) return false;
        if (targetFilter != PhenomenonType.None && slot.Req != targetFilter) return false;

        return true;
    }
}
