using System;
using System.Collections.Generic;
using UnityEngine;
public class Game_Quest : MonoBehaviour {
    public static Game_Quest Instance { get; private set; }
    [Header("Active & Available Quests")]
    public List<Quest> Quests = new();
    public event Action<Quest> OnQuestStarted;
    public event Action<Quest> OnQuestCompleted;
    public event Action<Quest> OnQuestFailed;
    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    public void StartQuest(Quest quest) {
        if (quest == null || quest.State != ObjectiveState.Inactive) return;
        if (!Quests.Contains(quest)) {
            Quests.Add(quest);
        }
        quest.OnCompleted += HandleQuestCompleted;
        quest.OnFailed += HandleQuestFailed;
        OnQuestStarted?.Invoke(quest);
        quest.Activate();
    }
    private void HandleQuestCompleted(Quest quest) {
        quest.OnCompleted -= HandleQuestCompleted;
        quest.OnFailed -= HandleQuestFailed;
        OnQuestCompleted?.Invoke(quest);
    }
    private void HandleQuestFailed(Quest quest) {
        quest.OnCompleted -= HandleQuestCompleted;
        quest.OnFailed -= HandleQuestFailed;
        OnQuestFailed?.Invoke(quest);
    }
    private void OnDestroy() {
        foreach (var q in Quests) {
            q?.Dispose();
        }
    }
    public string ExportJSON() {
        var allData = new AllQuestsSaveData();
        foreach (var q in Quests) {
            if (q != null) {
                allData.Quests.Add(q.GetSaveData());
            }
        }
        return JsonUtility.ToJson(allData, true);
    }
    public void LoadJson(string json) {
        if (string.IsNullOrEmpty(json)) return;
        var allData = JsonUtility.FromJson<AllQuestsSaveData>(json);
        foreach (var savedQuest in allData.Quests) {
            Quest targetQ = Quests.Find(q => q != null && q.ID == savedQuest.QuestID);
            if (targetQ == null) continue;
            targetQ.Dispose();
            targetQ.RestoreFromSave(savedQuest);
            if (targetQ.State == ObjectiveState.Active) {
                targetQ.OnCompleted -= HandleQuestCompleted;
                targetQ.OnFailed -= HandleQuestFailed;
                targetQ.OnCompleted += HandleQuestCompleted;
                targetQ.OnFailed += HandleQuestFailed;
            }
        }
    }
}
[System.Serializable]
public class Quest {
    public string ID;
    public string Title;
    public ObjectiveState State { get; private set; } = ObjectiveState.Inactive;
    public int CurrentStageIndex { get; private set; }
    public List<Quest_Stage> Stages = new();
    public event Action<Quest> OnStarted;
    public event Action<Quest, Quest_Stage> OnStageChanged;
    public event Action<Quest> OnCompleted;
    public event Action<Quest> OnFailed;
    public Quest_Stage CurrentStage => (CurrentStageIndex >= 0 && CurrentStageIndex < Stages.Count)
        ? Stages[CurrentStageIndex]
        : null;

    public void Activate() {
        if (State != ObjectiveState.Inactive) return;
        if (Stages == null || Stages.Count == 0) {
            State = ObjectiveState.Completed;
            OnCompleted?.Invoke(this);
            return;
        }
        State = ObjectiveState.Active;
        CurrentStageIndex = 0;
        OnStarted?.Invoke(this);
        StartCurrentStage();
    }
    public void Complete() {
        if (State == ObjectiveState.Completed) return;
        State = ObjectiveState.Completed;
        OnCompleted?.Invoke(this);
    }
    public void Fail() {
        if (State != ObjectiveState.Active) return;
        State = ObjectiveState.Failed;
        CurrentStage?.Dispose();
        OnFailed?.Invoke(this);
    }
    public void Dispose() {
        CurrentStage?.Dispose();
    }
    //
    private void StartCurrentStage() {
        var stage = CurrentStage;
        if (stage == null) {
            Complete();
            return;
        }
        stage.OnStageCompleted += HandleStageCompleted;
        stage.OnStageFailed += HandleStageFailed;
        stage.Activate();
        OnStageChanged?.Invoke(this, stage);
    }
    private void HandleStageCompleted(Quest_Stage stage) {
        stage.OnStageCompleted -= HandleStageCompleted;
        stage.OnStageFailed -= HandleStageFailed;
        CurrentStageIndex++;
        if (CurrentStageIndex >= Stages.Count) {
            Complete();
        }
        else { StartCurrentStage(); }
    }
    private void HandleStageFailed(Quest_Stage stage) {
        stage.OnStageCompleted -= HandleStageCompleted;
        stage.OnStageFailed -= HandleStageFailed;
        Fail();
    }
    //
    public QuestSaveData GetSaveData() {
        var data = new QuestSaveData() {
            QuestID = this.ID,
            State = this.State,
            CurrentStageIndex = this.CurrentStageIndex
        };
        foreach (var stage in Stages) {
            data.Stages.Add(stage.GetSaveData());
        }
        return data;
    }
    public void RestoreFromSave(QuestSaveData data) {
        if (data == null) return;
        State = data.State;
        CurrentStageIndex = data.CurrentStageIndex;
        for (int i = 0; i < Stages.Count && i < data.Stages.Count; i++) {
            Stages[i].RestoreFromSave(data.Stages[i]);
        }
        if (State == ObjectiveState.Active && CurrentStage != null) {
            CurrentStage.OnStageCompleted += HandleStageCompleted;
            CurrentStage.OnStageFailed += HandleStageFailed;
        }
    }
}
[Serializable]
public class Quest_Stage {
    public string StageName;
    public ObjectiveMode Mode = ObjectiveMode.Continue;
    [SerializeReference]
    [SubclassSelector]
    public List<Quest_Objective> Objectives = new();
    public List<Quest_Spawn> Spawns = new();
    public ObjectiveState State { get; private set; } = ObjectiveState.Inactive;
    private int currentSequentialIndex;
    public event Action<Quest_Stage> OnStageCompleted;
    public event Action<Quest_Stage> OnStageFailed;
    private List<GameObject> spawnedInst = new();
    public void Activate() {
        if (State != ObjectiveState.Inactive) return;
        if (Objectives == null || Objectives.Count == 0) {
            CompleteStage();
            return;
        }
        State = ObjectiveState.Active;
        SpawnStageObjects();
        if (Mode == ObjectiveMode.Continue) {
            currentSequentialIndex = 0;
            ActivateSingleObjective(Objectives[currentSequentialIndex]);
        }
        else {
            foreach (var obj in Objectives) {
                ActivateSingleObjective(obj);
            }
        }
    }
    private void SpawnStageObjects() {
        if (Spawns == null) return;
        foreach (var s in Spawns) {
            if (s == null || s.prefab == null) continue;
            Quaternion rot = Quaternion.Euler(s.Rot.x, s.Rot.y, 0f);
            GameObject inst = UnityEngine.Object.Instantiate(s.prefab, s.Pos, rot);
            if (s.DestroyOnFinish) { spawnedInst.Add(inst); }
        }
    }
    private void CleanupSpawns() {
        foreach (var i in spawnedInst) {
            if (i != null) UnityEngine.Object.Destroy(i);
        } spawnedInst.Clear();
    }
    private void ActivateSingleObjective(Quest_Objective obj) {
        obj.OnCompleted += HandleObjectiveCompleted;
        obj.OnFail += HandleObjectiveFailed;
        obj.Activate();
    }
    private void HandleObjectiveCompleted(Quest_Objective obj) {
        obj.OnCompleted -= HandleObjectiveCompleted;
        obj.OnFail -= HandleObjectiveFailed;
        if (State != ObjectiveState.Active) return;
        switch (Mode) {
            case ObjectiveMode.Continue:
                currentSequentialIndex++;
                if (currentSequentialIndex >= Objectives.Count) {
                    CompleteStage();
                }
                else {
                    ActivateSingleObjective(Objectives[currentSequentialIndex]);
                }
                break;
            case ObjectiveMode.Or:
                Dispose();
                CompleteStage();
                break;
            case ObjectiveMode.And:
                bool allDone = true;
                foreach (var o in Objectives) {
                    if (o.State != ObjectiveState.Completed) {
                        allDone = false;
                        break;
                    }
                }
                if (allDone) CompleteStage();
                break;
        }
    }
    private void HandleObjectiveFailed(Quest_Objective obj) {
        obj.OnCompleted -= HandleObjectiveCompleted;
        obj.OnFail -= HandleObjectiveFailed;
        if (State != ObjectiveState.Active) return;
        if (Mode == ObjectiveMode.Or) {
            bool allFailed = true;
            foreach (var o in Objectives) {
                if (o.State != ObjectiveState.Failed) {
                    allFailed = false;
                    break;
                }
            }
            if (!allFailed) return;
        }

        Dispose();
        State = ObjectiveState.Failed;
        OnStageFailed?.Invoke(this);
    }
    private void CompleteStage() {
        if (State == ObjectiveState.Completed) return;
        CleanupSpawns();
        State = ObjectiveState.Completed;
        OnStageCompleted?.Invoke(this);
    }
    public void Dispose() {
        if (Objectives == null) return;
        foreach (var obj in Objectives) {
            if (obj == null) continue;
            obj.OnCompleted -= HandleObjectiveCompleted;
            obj.OnFail -= HandleObjectiveFailed;
            obj.Dispose();
        }
    }
    //
    public StageSaveData GetSaveData() {
        var data = new StageSaveData() {
            State = this.State,
            CurrentSequentialIndex = this.currentSequentialIndex
        };
        foreach (var obj in Objectives) {
            if (obj == null) continue;
            data.Objectives.Add(new ObjectiveSaveData()
            {
                ObjectiveID = obj.ID,
                State = obj.State,
                CurrentProgress = obj.CurrentProgress,
            });
        }
        return data;
    }
    public void RestoreFromSave(StageSaveData data) {
        if (data == null) return;
        State = data.State;
        currentSequentialIndex = data.CurrentSequentialIndex;
        if (State == ObjectiveState.Active) {
            SpawnStageObjects();
        }
        foreach (var savedObj in data.Objectives) {
            var targetObj = Objectives.Find(o => o != null && o.ID == savedObj.ObjectiveID);
            if (targetObj != null) {
                targetObj.RestoreProgress(savedObj.CurrentProgress, savedObj.State);
                if (targetObj.State == ObjectiveState.Active) {
                    targetObj.OnCompleted += HandleObjectiveCompleted;
                    targetObj.OnFail += HandleObjectiveFailed;
                }
            }
        }
    }
}