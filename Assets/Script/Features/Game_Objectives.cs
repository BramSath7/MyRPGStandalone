using UnityEngine;
[System.Serializable]
public class Quest_Spawn {
    public GameObject prefab;
    public Vector2 Pos;
    public Vector2 Rot;
    public bool DestroyOnFinish = true;
}
[System.Serializable]
public abstract class Quest_Objective {
    public string ID;
    public string Name;
    [TextArea] public string Desc;
    // Update ke UI
    public event System.Action<Quest_Objective> OnStarted;
    public event System.Action<Quest_Objective, float> OnProgressChanged;
    public event System.Action<Quest_Objective> OnCompleted;
    public event System.Action<Quest_Objective> OnFail;
    public ObjectiveState State = ObjectiveState.Inactive;
    public int CurrentProgress { get; private set; }
    public int LimitProgress = 1;
    public float ProgressRatio => LimitProgress > 0 ? Mathf.Clamp01((float)CurrentProgress / LimitProgress) : 1f;
    public virtual void Initialize() { }
    public virtual void Dispose() { }
    public virtual void Update(float dt) { }
    //
    public void Activate() {
        if (State != ObjectiveState.Inactive) return;
        State = ObjectiveState.Active;
        CurrentProgress = 0;
        Initialize();
        OnStarted?.Invoke(this);
        OnProgressChanged?.Invoke(this, 0f);
        if (CurrentProgress >= LimitProgress) { Complete(); }
    }
    public void Complete() {
        if (State == ObjectiveState.Completed) return;
        State = ObjectiveState.Completed;
        CurrentProgress = LimitProgress;
        Dispose();
        OnCompleted?.Invoke(this);
    }
    public void Fail() {
        if (State != ObjectiveState.Active) return;
        State = ObjectiveState.Failed;
        Dispose();
        OnFail?.Invoke(this);
    }
    //
    public void RestoreProgress(int savedProgress, ObjectiveState savedState) {
        State = savedState;
        CurrentProgress = Mathf.Clamp(savedProgress, 0, LimitProgress);
        if (State == ObjectiveState.Active) {
            Initialize();
            OnStarted?.Invoke(this);
            OnProgressChanged?.Invoke(this, ProgressRatio);
        }
    }
    public void AddProgress(int point = 1) {
        if (State != ObjectiveState.Active) return;
        CurrentProgress = Mathf.Min(CurrentProgress + point, LimitProgress);
        OnProgressChanged?.Invoke(this, ProgressRatio);
        if (CurrentProgress >= LimitProgress) { Complete(); }
    }
    public void SetProgress(int value)
    {
        if (State != ObjectiveState.Active) return;
        CurrentProgress = Mathf.Clamp(value, 0, LimitProgress);
        OnProgressChanged?.Invoke(this, ProgressRatio);
        if (CurrentProgress >= LimitProgress) { Complete(); }
    }
    public void UpdateProgress(float ratio) {
        OnProgressChanged?.Invoke(this, ratio);
    }
}
//
[System.Serializable]
public class O_Eliminate : Quest_Objective {
    public string MobID;
    public override void Initialize() {
        NotifyCombat.OnEnemyKilled += OnEnemyKilled;
    }
    public override void Dispose() {
        NotifyCombat.OnEnemyKilled -= OnEnemyKilled;
    }
    private void OnEnemyKilled(MobRuntime mob) {
        if (mob.ID == MobID) { AddProgress(1); }
    }
}
[System.Serializable]
public class O_Survive : Quest_Objective {
    public float LimitTime;
    private float timer;
    public override void Initialize() {
        timer = 0f;
        NotifyTime.OnTick += Update;
        NotifyCombat.OnUnitKilled += OnPlayerDead;
    }
    public override void Dispose() {
        NotifyTime.OnTick -= Update;
        NotifyCombat.OnUnitKilled -= OnPlayerDead;
    }
    public override void Update(float dt) {
        if (State != ObjectiveState.Active) return;
        timer = Mathf.Min(timer + dt, LimitTime);
        UpdateProgress(LimitTime > 0 ? timer / LimitTime : 1f);
        if (timer >= LimitTime) {
            AddProgress();
        }
    }
    private void OnPlayerDead(Unit unit) { if (unit.IsPlayer) Fail(); }
}
public class O_DestroyProp: Quest_Objective {
    public string PropID;
    public override void Initialize()
        => GameNotify.OnPropDestroyed += HandlePropDestroyed;
    public override void Dispose()
        => GameNotify.OnPropDestroyed -= HandlePropDestroyed;
    private void HandlePropDestroyed(string destroyed)
    {
        if (destroyed == PropID) { AddProgress(1); }
    }
}
//
[System.Serializable]
public class O_Collection : Quest_Objective {
    public string ItemID;
    public override void Initialize() 
        => GameNotify.OnItemGain += OnItemGain;
    public override void Dispose()
        => GameNotify.OnItemGain -= OnItemGain;
    private void OnItemGain(ItemCollection item, int amount) {
        if (item.Name == ItemID) {
            SetProgress(amount);
        }
    }
}
[System.Serializable]
public class O_Transaction: Quest_Objective {
    public string BuyID;
    public override void Initialize() 
        => GameNotify.OnShopBuy += OnItemTransaction;
    public override void Dispose() 
        => GameNotify.OnShopBuy -= OnItemTransaction;
    private void OnItemTransaction(Shop_Item item) {
        if (item.ID == BuyID) {
            SetProgress(item.SelectedValue);
        }
    }
}
[System.Serializable]
public class O_UseItem: Quest_Objective {
    public string ItemId;
    private void HandleItemUse(string useItem) {
        if (useItem == ItemId) AddProgress(1);
    }
}
[System.Serializable]
public class O_GiveItem: Quest_Objective {
    public string NpcID;
    public string ItemID;
    private void HandleItem(string npcId, string itemId, int amount) {
        if (npcId == NpcID && itemId == ItemID) AddProgress(amount);
    }
}
// Watch Record
[System.Serializable]
public class O_Cutscene: Quest_Objective {
    public string CutsceneID;
    public override void Initialize() {
        GameNotify.OnCutsceneFinished += HandleCutscene;
        GameNotify.RequestPlayCutscene(CutsceneID);
    }
    public override void Dispose() {
        GameNotify.OnCutsceneFinished -= HandleCutscene;
    }
    private void HandleCutscene(string id) {
        if (id == CutsceneID) { Complete(); }
    }
}
[System.Serializable]
public class O_DialogEnd: Quest_Objective {
    public string DialogID;
    public override void Initialize() {
        GameNotify.OnDialogEnded += OnDialogEnd;
    }
    public override void Dispose() {
        GameNotify.OnDialogEnded -= OnDialogEnd;
    }
    private void OnDialogEnd(string dialogID) {
        if (dialogID == DialogID) {  Complete(); }
    }
}
[System.Serializable]
public class O_SystemAct: Quest_Objective {
    public string ActionTag;
    public override void Initialize() {
        GameNotify.TriggerSystemAct(ActionTag);
        Complete();
    }
}
//
[System.Serializable]
public class O_Discovery : Quest_Objective {
    public string NewZoneID;
    public override void Initialize()
        => GameNotify.OnZoneDiscover += OnDiscover;
    public override void Dispose()
        => GameNotify.OnZoneDiscover -= OnDiscover;
    private void OnDiscover(string newZone)
    {
        if (newZone == NewZoneID) { Complete(); }
    }
}
[System.Serializable]
public class O_Interact: Quest_Objective {
    public string InteractID;
    public override void Initialize() {
        GameNotify.OnPlayerDetected += PlayerDetected;
    }
    public override void Dispose()
    {
        GameNotify.OnPlayerDetected -= PlayerDetected;
    }
    private void PlayerDetected() {
        
    }
}
[System.Serializable]
public class O_ReachLocation: Quest_Objective {
    public float Radius = 2f;
    private Transform Player;
    private Transform Target;
    public override void Initialize() => NotifyTime.OnTick += CheckDistance;
    public override void Dispose() => NotifyTime.OnTick -= CheckDistance;
    private void CheckDistance(float dt) {
        if (State != ObjectiveState.Active) return;
        if (Player == null || Target == null) {
            ResetPlayerTarget();
            return;
        }
        float dist = Vector2.Distance(Player.position, Target.position);
        if (dist <= Radius) {
            Complete();
        }
    }
    private void ResetPlayerTarget() {
        Player = Standalone_Manager.Instance.LoadedObject.transform;
    }
}
[System.Serializable]
public class O_Escort: Quest_Objective {
    public string NPCID;
    public Vector2 Dest;
    public float ArrivalRadius = 1.5f;
    public override void Initialize() {
        NotifyTime.OnTick += TrackNPC;
        GameNotify.OnNPCDied += HandleNPCDied;
    }
    public override void Dispose()
    {
        NotifyTime.OnTick -= TrackNPC;
        GameNotify.OnNPCDied -= HandleNPCDied;
    }
    private void TrackNPC(float dt) {
        if (State != ObjectiveState.Active) return;
        Vector2 npcPos = Vector2.zero; // NPCManager.GetPos(npcID)
        if (Vector2.Distance(npcPos, Dest) <= ArrivalRadius) {
            Complete();
        }
    }
    private void HandleNPCDied(string deadNpc) {
        if (deadNpc == NPCID) Fail();
    }
}