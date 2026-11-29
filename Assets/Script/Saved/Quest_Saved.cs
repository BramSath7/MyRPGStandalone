using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class AllQuestsSaveData
{
    public List<QuestSaveData> Quests = new();
}

[Serializable]
public class QuestSaveData {
    public string QuestID;
    public ObjectiveState State;
    public int CurrentStageIndex;
    public List<StageSaveData> Stages = new();
}

[Serializable]
public class StageSaveData {
    public ObjectiveState State;
    public int CurrentSequentialIndex;
    public List<ObjectiveSaveData> Objectives = new();
}

[Serializable]
public class ObjectiveSaveData {
    public string ObjectiveID;
    public ObjectiveState State;
    public int CurrentProgress;
}

